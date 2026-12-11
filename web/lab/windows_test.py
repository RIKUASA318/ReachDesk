"""Observe and approve only a named test request on the disposable ReachDesk installation."""
import os
import subprocess
import sys
import time
from pathlib import Path
from pywinauto import Desktop
import psutil

app=Path(os.environ['ProgramFiles'])/'ReachRemote/ReachRemote.exe'
out=Path('lab-results').resolve()
out.mkdir(exist_ok=True)
base=subprocess.check_output(['wsl','-d','Debian','--','pwd'],text=True).strip()
def wait_for(test,desc,process=None,timeout=65):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        if process and process.poll() is not None: raise RuntimeError(f'Browser exited {process.returncode} while waiting for {desc}')
        result=test()
        if result:return result
        time.sleep(.35)
    raise RuntimeError('Timed out: '+desc)
def registered():
    # The ID must actually be registered on this run's isolated hbbs before the browser starts.
    value=subprocess.check_output([str(app),'--get-id'],text=True).strip()
    if not value.isdecimal():return
    db='/var/tmp/reach-lab/db_v2.sqlite3'
    count=subprocess.check_output(['wsl','-d','Debian','--','sqlite3',db,f"select count(*) from peer where id='{value}'"],text=True).strip()
    return value if count=='1' else None
def find_prompt(action):
    for window in Desktop(backend='uia').windows():
        try:
            if Path(psutil.Process(window.process_id()).exe())!=app:continue
            elements=window.descendants()
            if not any('ReachDesk Web' in e.window_text() for e in elements):continue
            labels=['Reject','拒绝'] if action=='deny' else ['Allow this connection','允许本次连接']
            for el in elements:
                if any(x in el.window_text() for x in labels) and el.is_enabled():
                    return window,el
        except (psutil.Error,OSError):continue
def choose(action):
    proc=subprocess.Popen(['wsl','-d','Debian','-u','tester','--','python3',base+'/web/lab/browser_test.py',device,action,base+'/lab-results'])
    fixture=None
    try:
        wait_for(lambda:(out/(action+'-waiting')).is_file(),'waiting for Windows approval',proc)
        window,button=wait_for(lambda:find_prompt(action),'ReachDesk Web local approval dialog',proc)
        window.set_focus()
        button.click_input()
        if action=='accept':
            fixture=subprocess.Popen([sys.executable,'web/lab/fixture.py',str(out)])
        assert proc.wait(timeout=110)==0
    finally:
        if fixture:fixture.terminate()
        if proc.poll() is None:proc.terminate()
device=wait_for(registered,'new device registered on private hbbs')
choose('deny')
choose('accept')
