"""Build the standalone, network-free game using only Python's standard library."""
import base64
import json
import re
import zipfile
from pathlib import Path

ROOT = Path(__file__).resolve().parent
MIME = {'.webp':'image/webp', '.png':'image/png', '.ttf':'font/ttf', '.wav':'audio/wav', '.mp3':'audio/mpeg'}

def inline(url):
    path = ROOT / url.split('?')[0]
    return 'data:' + MIME[path.suffix] + ';base64,' + base64.b64encode(path.read_bytes()).decode('ascii')

def build():
    html = (ROOT / 'index.html').read_text(encoding='utf-8')
    player = (ROOT / 'player.js').read_text(encoding='utf-8')
    raw = player.split('const assets = ')[1].split(';')[0]
    assets = json.loads(raw)
    for category in ('art', 'sfx'):
        assets[category] = {k:inline(v) for k,v in assets[category].items()}
    assets['music'] = inline(assets['music'])
    html = html.replace('url("cover.webp")', 'url("' + assets['art']['cover'] + '")')
    assets['fonts'] = [inline(v) for v in assets['fonts']]
    player = player.replace(raw, json.dumps(assets, separators=(',', ':')), 1)
    html = re.sub(r'<link rel="(?:preload|canonical)"[^>]*>\n', '', html)
    html = html.replace('href="Assets/Resources/crate.png"', 'href="'+assets['art']['crate']+'"')
    html = re.sub(r'<nav aria-label="Game downloads">.*?</nav>', '', html, flags=re.S)
    scripts = {'flight':(ROOT / 'flight.js').read_text(encoding='utf-8'), 'player':player}
    for name, code in scripts.items():
        html, count = re.subn(r'<script src="\./' + name + r'\.js[^"]*"></script>',
                              lambda _: '<script>\n' + code + '\n</script>', html)
        assert count == 1, name
    with zipfile.ZipFile(ROOT / 'OrbitSalvage-Offline.zip','w',zipfile.ZIP_DEFLATED, compresslevel=9) as z:
        z.writestr('OrbitSalvage.html', html)

if __name__ == '__main__':
    build()
