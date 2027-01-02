"""Offline smoke test for the same-camera comparison gallery. Optional Playwright dependency."""
import argparse
from pathlib import Path
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]


def check(browser, viewport, screenshot, include_video, portable):
    ctx = browser.new_context(viewport=dict(width=viewport[0], height=viewport[1]), offline=True)
    page = ctx.new_page()
    failures = []
    page.on('pageerror', lambda error: failures.append(str(error)))
    page.on('requestfailed', lambda req: failures.append(req.url))
    page.on('request', lambda req: failures.append(req.url) if not req.url.startswith(('file:', 'data:', 'blob:')) else None)
    file = ROOT / ('Builds/七灯归途-美术对照.html' if portable else 'Docs/美术前后对照.html')
    page.goto(file.as_uri(), wait_until='load')
    page.wait_for_selector('#now')
    assert page.locator('#title').inner_text() == '余灯驿'
    assert page.locator('nav button').count() == 6
    assert page.locator('.side button').count() == 9
    if screenshot:
        page.screenshot(path=screenshot)
    assert page.evaluate('document.body.scrollWidth<=window.innerWidth')
    size = page.locator('#slider').bounding_box()
    page.mouse.move(size['x'] + size['width'] * .33, size['y']+36)
    page.mouse.down()
    page.mouse.move(size['x'] + size['width'] * .8, size['y'] + 36, steps=8)
    page.mouse.up()
    assert 78 <= int(page.locator('#slider').input_value()) <= 84
    for button, value in [('before', '100'), ('after', '0')]:
        page.locator('#' + button).click()
        assert page.locator('#slider').input_value() == value
    page.locator('#compare').click()
    assert 78 <= int(page.locator('#slider').input_value()) <= 84
    page.locator('#next').click()
    assert page.locator('#title').inner_text() == '火塘前'
    page.keyboard.press('ArrowLeft')
    assert page.locator('#title').inner_text() == '余灯驿'
    rows = 0
    for i in range(6):
        page.locator('nav button').nth(i).click()
        total = page.locator('.side button').count()
        assert total == (9, 7, 6, 3, 7, 8)[i]
        for j in range(total):
            page.locator('.side button').nth(j).click()
            assert page.evaluate("""async () => {
                let all = Array.from(document.querySelectorAll('.stage img')).filter(img=>img.offsetWidth)
                for(let img of all)await img.decode()
                return all.length === (single?1:2) && all.every(img=>img.naturalWidth>900) &&
                  (all.length===1 || (all[0].naturalWidth===all[1].naturalWidth &&
                     all[0].naturalHeight===all[1].naturalHeight && all[0].src!==all[1].src)) &&
                  document.body.scrollWidth<=window.innerWidth && byId('fail').hidden &&
                  byId('title').textContent===document.querySelector('.side [aria-pressed=true]').title
            }"""), (i, j, page.url)
            rows += 1
        if i == 4:
            assert page.locator('#left').inner_text() == '普攻'
            assert page.locator('#right').inner_text() == '蓄力'
    assert not page.locator('#slider').is_visible()
    page.reload(wait_until='load')
    assert page.locator('#title').inner_text().endswith('化影闪避')
    assert not failures, failures[:4]
    if include_video:
        if not portable:
            video = ROOT / 'Docs/Preview/Atelier.mp4'
            assert video.is_file() and video.stat().st_size > 1000000
        page.locator('.play').click()
        page.wait_for_selector('dialog[open] video', state='visible')
        page.wait_for_function('document.querySelector("video").readyState>=2')
        dims = page.locator('video').evaluate('v => [v.videoWidth, v.videoHeight, v.duration]')
        assert dims[:2] == ([1280, 720] if portable else [1920, 1080]) and dims[2] > 25, dims
        page.locator('video').evaluate('v => { v.muted=true; v.currentTime=15; return v.play() }')
        page.wait_for_function('document.querySelector("video").currentTime>15.15')
        page.keyboard.press('Escape')
        page.wait_for_function('!document.querySelector("dialog").open && document.querySelector("video").paused')
        assert not failures, failures[:6]
    print('Atelier gallery PASS', 'standalone' if portable else 'project', viewport, rows, 'entries, offline, keyboard, drag, compare, links', 'and video' if include_video else '')
    ctx.close()


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('--channel', default='msedge')
    p.add_argument('--screens', action='store_true')
    p.add_argument('--skip-video', action='store_true')
    p.add_argument('--portable', action='store_true')
    arg = p.parse_args()
    with sync_playwright() as api:
        browser = api.chromium.launch(channel=arg.channel, headless=True)
        for dim in ((1440, 900), (390, 844)):
            snap = ROOT / ('Logs/Gallery-' + str(dim[0]) + '.jpg')
            if arg.screens:
                snap.parent.mkdir(parents=True, exist_ok=True)
            check(browser, dim, str(snap) if arg.screens else '', not arg.skip_video, arg.portable)
        browser.close()
