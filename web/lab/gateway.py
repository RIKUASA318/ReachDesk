"""Loopback-only static site and fixed WebSocket routes for the disposable guest."""
import asyncio
import sys
from pathlib import Path
from aiohttp import web, ClientSession, WSMsgType

root = Path(sys.argv[1]).resolve()
public_key = Path(sys.argv[2]).read_text().strip()
origin = 'http://127.0.0.1:38080'

async def proxy(request):
    if request.headers.get('Origin') != origin:
        raise web.HTTPForbidden()
    port = {'id': 21118, 'relay': 21119}[request.match_info['service']]
    async with ClientSession() as client:
        async with client.ws_connect(f'http://127.0.0.1:{port}/', max_msg_size=32 << 20) as backend:
            browser = web.WebSocketResponse(max_msg_size=32 << 20)
            await browser.prepare(request)
            async def forward(source, dest):
                async for msg in source:
                    if msg.type != WSMsgType.BINARY:
                        break
                    await dest.send_bytes(msg.data)
            tasks = [asyncio.create_task(forward(a,b)) for a,b in [(browser,backend),(backend,browser)]]
            try:
                await asyncio.wait(tasks, return_when=asyncio.FIRST_COMPLETED)
            finally:
                for task in tasks: task.cancel()
                await asyncio.gather(*tasks, return_exceptions=True)
                await browser.close()
            return browser

async def config(request):
    return web.json_response({'publicKey':public_key}, headers={'Cache-Control':'no-store'})
async def home(request):
    return web.FileResponse(root / 'index.html')
app = web.Application()
app.router.add_get('/ws/{service:id|relay}', proxy)
app.router.add_get('/config.json', config)
app.router.add_get('/', home)
app.router.add_static('/', root)
web.run_app(app,host='127.0.0.1',port=38080)
