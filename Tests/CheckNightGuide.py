"""Exercise the offline guide with no network. Optional dependency: Playwright for Python."""
import argparse
from pathlib import Path

from playwright.sync_api import sync_playwright

PROJECT = Path(__file__).resolve().parents[1]


def check_shelves(page):
    result = page.evaluate("""async () => {
        const seen = new Set(), images = [], issues = [];
        let count = 0;
        const original = draw;
        // Inspect each generated vertex buffer once without repainting the whole shelf.
        try {
            draw = () => {};
            for (let g = 0; g < 5; g++) {
                const n = [7, 7, 9, 6, 5][g];
                for (let i = 0; i < n; i++) {
                    let options = g === 1 ? arms[i][0].length : 1;
                    for (let j = 0; j < options; j++) {
                        if (g === 1) picked[i] = j;
                        select(g, i);
                        count++;
                        if (/undefined|NaN/.test(document.body.innerText)) issues.push([g, i, j]);
                        if (cv.hidden) {
                            images.push($('#scene img').src);
                        } else {
                            if (vertices.length % 27 || !vertices.length || !vertices.every(Number.isFinite))
                                issues.push([g, i, 'mesh']);
                            seen.add(g + '/' + i + '/' + j);
                        }
                    }
                }
            }
        } finally {
            draw = original;
            select(0, 6);
        }
        const ready = await Promise.all(images.map(url => new Promise(ok => {
            const img = new Image();
            img.onload = () => ok(1);
            img.onerror = () => ok(0);
            img.src = url;
        })));
        return [count, seen.size, ready.reduce((a,b) => a+b, 0), issues];
    }""")
    assert result == [58, 43, 15, []], result
    page.locator('#more').click()
    assert page.evaluate("scale > 1")
    page.locator('#reset').click()
    yaw = page.evaluate('yaw')
    area = page.locator("canvas").bounding_box()
    x, y = area["x"] + area["width"] / 2, area["y"] + area["height"] / 2
    page.mouse.move(x, y)
    page.mouse.down()
    page.mouse.move(x + 86, y - 23, steps=3)
    page.mouse.up()
    assert page.evaluate("yaw") != yaw
    page.locator('#reset').click()
    assert abs(page.evaluate("yaw") - yaw) < 0.001
    print("PASS 58 views, 43 mesh buffers, 15 photos, 3D controls")


def check_layout(page, selectors):
    for w, h in [(320, 640), (390, 844), (684, 365), (840, 820),
                 (860, 660), (1366, 768), (1920, 1080)]:
        page.set_viewport_size({"width": w, "height": h})
        issues = page.evaluate("""selectors => selectors.filter(selector => {
            const item = document.querySelector(selector);
            return !item || item.scrollWidth > item.clientWidth + 1;
        })""", selectors)
        assert not issues, (w, h, issues)
    page.set_viewport_size({"width": 1366, "height": 768})


def check_atlas(page):
    page.locator("#atlas").click()
    assert page.evaluate("enamel.length") == 96
    assert page.evaluate("sections.flatMap(s=>s[1]).sort((a,b)=>a-b).every((v,k)=>k===v)")
    for i in range(12):
        page.locator("#kinds button").nth(i).click()
        count = page.evaluate("n => n === 0 ? 96 : sections[n-1][1].length", i)
        assert page.locator('#pieces button').count() == count
    page.locator("#kinds button").first.click()
    assert page.evaluate("""() => Array.from(document.querySelectorAll('#pieces button')).every((b,i) => {
        b.click();
        return document.querySelector('#portrait h2').textContent === enamel[i][0]
            && b.getAttribute('aria-pressed') === 'true';
    })""")
    page.locator("#pieces button").nth(95).focus()
    page.keyboard.press("ArrowRight")
    assert page.locator('#portrait h2').text_content() == '剑卫'
    check_layout(page, ['dialog', '.library', '#kinds', '#pieces', '#portrait'])
    page.keyboard.press("Escape")
    print("PASS 96 icon entries, tabs, keyboard and mobile layout")


def check_movie(page):
    page.locator('#film').click()
    page.wait_for_function("document.querySelector('video')?.currentTime > 0", timeout=15000)
    video = page.evaluate("""() => {
        const v = document.querySelector('video');
        return [v.videoWidth, v.videoHeight, v.duration];
    }""")
    strip = page.locator('.chapterstrip button')
    assert strip.count() == 8
    for i in range(8):
        strip.nth(i).click()
        page.wait_for_function("""i => {
            const v = document.querySelector('video');
            const item = document.querySelector('.chapterstrip button[aria-current]');
            return Math.abs(v.currentTime-chapters[i][0]) < 2 && v.readyState > 1 && !v.seeking
                && item && item.dataset.jump === String(i);
        }""", arg=i, timeout=7000)
    page.evaluate("document.querySelector('video').pause()")
    check_layout(page, ['dialog', '.chapterstrip', 'video', '#detail'])
    page.keyboard.press("Escape")
    page.wait_for_selector("video", state="detached", timeout=3000)
    print("PASS 8 video chapters, mobile layout, player cleanup", video)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--channel", default="msedge", help="Installed browser channel, such as msedge or chrome")
    parser.add_argument("--source", action="store_true", help="Check the Docs page instead of the standalone file")
    args = parser.parse_args()
    src = ("Docs/夜航图鉴.html" if args.source else "Builds/七灯归途-夜航图鉴.html")
    page_url = (PROJECT / src).resolve(strict=True).as_uri()
    with sync_playwright() as api:
        for fallback in (False, True):
            flags = ['--disable-webgl'] if fallback else ['--use-angle=swiftshader', '--enable-unsafe-swiftshader']
            browser = api.chromium.launch(channel=args.channel, headless=True, args=flags)
            try:
                page = browser.new_page(viewport={"width": 1366, "height": 768}, offline=True)
                issues = []
                page.on("pageerror", lambda err: issues.append(str(err)[:120]))
                page.on("requestfailed", lambda r: issues.append(r.url[:100]) if r.resource_type != "media" else None)
                page.goto(page_url, wait_until="load")
                assert page.evaluate("!!gl") != fallback
                assert page.evaluate("Object.keys(storehouse).length") == 43
                if fallback:
                    page.locator('#rack button').nth(6).click()
                    assert page.evaluate("!cv.hidden && cv.toDataURL().length > 18000")
                    print("PASS canvas fallback without WebGL")
                else:
                    check_shelves(page)
                    check_atlas(page)
                    check_movie(page)
                assert not issues, issues
            finally:
                browser.close()


if __name__ == "__main__":
    main()
