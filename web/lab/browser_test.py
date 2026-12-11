"""Drive an actual browser on the Linux VM, using only ReachDesk's web UI."""
import io
import secrets
import sys
import subprocess
from urllib.request import urlopen
from urllib.error import URLError
import time
from pathlib import Path
from PIL import Image
from selenium import webdriver
from selenium.webdriver.common.action_chains import ActionChains
from selenium.webdriver.chrome.service import Service
from selenium.webdriver.common.by import By
from selenium.webdriver.support.ui import WebDriverWait

device, outcome, folder = sys.argv[1:]
folder=Path(folder)
options = webdriver.ChromeOptions()
for arg in ['--headless','--disable-dev-shm-usage','--window-size=1100,840','--no-first-run']:
    options.add_argument(arg)
options.set_capability('goog:loggingPrefs', {'browser':'ALL'})
web=Path(__file__).resolve().parents[1]
gateway=subprocess.Popen([sys.executable,'-u',str(web/'lab/gateway.py'),str(web/'dist'),'/var/tmp/reach-lab/id_ed25519.pub'])
for _ in range(60):
    if gateway.poll() is not None: raise RuntimeError('Local web gateway exited')
    try:
        with urlopen('http://127.0.0.1:38080/config.json',timeout=.5) as response:
            assert response.status==200
        break
    except URLError:
        time.sleep(.2)
else: raise RuntimeError('Local web gateway did not become ready')
browser=webdriver.Chrome(options=options,service=Service("/usr/bin/chromedriver"))
def status(): return browser.find_element(By.ID,'status').text
def wait(check): return WebDriverWait(browser,65).until(lambda _: check())
def signal(name): (folder/name).touch()
try:
    browser.get('http://127.0.0.1:38080/')
    browser.find_element(By.ID,'device').send_keys(device)
    browser.find_element(By.ID,'start').click()
    wait(lambda:'等待对方' in status() or '连接未完成' in status())
    assert '等待对方' in status(),status()
    assert not browser.find_elements(By.TAG_NAME,'canvas')
    signal(outcome+'-waiting')
    if outcome=='deny':
        wait(lambda: '连接未完成' in status() or '已结束' in status())
        assert not browser.find_elements(By.TAG_NAME,'canvas')
        print('Denied by Windows user. No desktop or input target.',flush=True)
    else:
        wait(lambda: browser.find_elements(By.CSS_SELECTOR,'canvas[data-rendered=true]'))
        canvas=browser.find_element(By.TAG_NAME,'canvas')
        def shows_target():
            # The Windows fixture paints its central working area teal.
            image=Image.open(io.BytesIO(canvas.screenshot_as_png)).convert('RGB')
            return any(max(abs(a-b) for a,b in zip(rgb,(15,118,110)))<16 and n>image.width*image.height*.1 for n,rgb in image.getcolors(image.width*image.height))
        wait(shows_target)
        browser.save_screenshot(str(folder/'session.png'))
        token='reach'+secrets.token_hex(4)
        (folder/'expected').write_text(token)
        ActionChains(browser).move_to_element(canvas).click().send_keys(token).perform()
        wait(lambda:(folder/'input.txt').exists() and (folder/'input.txt').read_text()==token)
        assert (folder/'remote-click').exists()
        browser.find_element(By.ID,'end').click()
        wait(lambda: not browser.find_elements(By.TAG_NAME,'canvas'))
        assert browser.current_url=='http://127.0.0.1:38080/'
        print('Decoded Windows surface, matched remote pixels, mouse click and typed nonce, disconnected on the same origin.',flush=True)
finally:
    print(browser.find_element(By.TAG_NAME,'body').text[:500],browser.get_log('browser')[-5:],flush=True)
    browser.quit()
    gateway.terminate()
    gateway.wait(5)
