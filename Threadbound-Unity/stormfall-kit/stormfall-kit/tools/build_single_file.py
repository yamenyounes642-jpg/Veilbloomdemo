"""Rebuild dist/stormfall.html: one self-contained file with the CSS, three.js and game code inlined.
Run from the kit folder:  python tools/build_single_file.py
"""
import re, pathlib
root = pathlib.Path(__file__).resolve().parent.parent
html = (root / 'index.html').read_text(encoding='utf-8')

def inline_css(m):
    return '<style>\n' + (root / m.group(1)).read_text(encoding='utf-8') + '\n</style>'

def inline_js(m):
    code = (root / m.group(1)).read_text(encoding='utf-8').replace('</script>', '<\\/script>')
    return '<script>\n' + code + '\n</script>'

html = re.sub(r'<link rel="stylesheet" href="([^"]+)">', inline_css, html)
html = re.sub(r'<script src="([^"]+)"></script>', inline_js, html)
out = root / 'dist' / 'stormfall.html'
out.parent.mkdir(exist_ok=True)
out.write_text(html, encoding='utf-8')
print(f'Wrote {out} ({out.stat().st_size // 1024} KB)')
