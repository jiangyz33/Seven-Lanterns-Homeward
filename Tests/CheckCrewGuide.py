"""Optional browser smoke test for the two local versions of the crew guide.

Requires playwright with its chromium distribution. Usage: python Tests/CheckCrewGuide.py
"""
from pathlib import Path
from playwright.sync_api import sync_playwright

ROOT = Path(__file__).resolve().parents[1]
CAP = ROOT/"Logs/CrewGuide"
CAP.mkdir(exist_ok=True,parents=True)
LANG = "zh en ja ko ru es fr de".split()
errors = []


def test(page, name, width, height):
    page.set_default_timeout(7000)
    page.set_viewport_size({"width":width, "height":height})
    page.emulate_media(reduced_motion="reduce")
    page.on("pageerror", lambda err:errors.append(str(err)[:160]))
    page.on("console", lambda obj:errors.append(obj.text[:160]) if obj.type=="error" else None)
    page.on("request",lambda req:errors.append(req.url[:120]) if req.url.startswith(("http:","https:")) else None)
    page.goto((ROOT/name).as_uri()+"#zh/3",wait_until="load",timeout=25000)
    assert page.locator("#lang").input_value() == "zh"
    assert page.locator("#tabs button").nth(2).get_attribute("aria-current") == "step"
    tabs, spots = page.locator("#tabs button"), page.locator(".target")
    def verify(i):
        page.wait_for_function("document.querySelector('#screen').naturalWidth>1000")
        assert tabs.nth(i).get_attribute("aria-current") == "step"
        assert spots.nth(i).get_attribute("aria-pressed") == "true"
        assert page.locator("#pages li").count() == 3
        assert not page.evaluate("document.documentElement.scrollWidth>innerWidth")
        assert page.locator("#pages h2").inner_text()==spots.nth(i).get_attribute("aria-label")
        assert page.evaluate("[...document.querySelectorAll('#tabs button')].every(e=>e.scrollWidth<=e.clientWidth+1)")
        assert "[" not in page.locator("#pages").inner_text()
    for code in LANG:
        page.select_option("#lang", code)
        page.wait_for_function("document.querySelector('#screen').complete")
        assert page.evaluate("document.documentElement.lang.split('-')[0]")==code
        for i in range(5):
            tabs.nth(i).click()
            verify(i)
            if (code,i) in {("zh",0),("de",2),("ru",3),("ko",1),("en",4)}:
                page.evaluate("scrollTo(0,0)")
                page.screenshot(path=str(CAP/f"{width}-{code}{i}.jpg"),full_page=True,type="jpeg",quality=92)
        if code=="zh" or code=="en":
            for i in range(5):
                spots.nth(i).click()
                verify(i)
    page.locator(".other").first.click()
    verify(1)
    tabs.nth(4).click()
    assert page.locator("#tabs button").nth(4).evaluate("b=>getComputedStyle(b).backgroundColor=='rgb(247, 242, 230)'")
    page.keyboard.press("ArrowRight")
    verify(0)
    page.click("#back")
    verify(4)
    page.click("#next")
    verify(0)
    page.close()
    print(f"GUIDE PASS {width} languages=8 topics=40 hotspots=10 keyboard=1 offline={name.startswith('Builds')}", flush=True)


if __name__=="__main__":
    with sync_playwright() as auto:
        browser=auto.chromium.launch(headless=True,executable_path=auto.chromium.executable_path)
        try:
            for item in [("Docs/一起上船.html",1440,900),("Docs/一起上船.html",390,844),("Builds/七灯归途-八语同行.html",320,640),
                         ("Builds/七灯归途-八语同行.html",1024,740)]:
                test(browser.new_page(),*item)
        finally:
            browser.close()
            if errors:
                print("errors",errors[:4])
        assert not errors
