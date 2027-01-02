"""Check the reading copy and optionally the standalone Cloudmere gallery in Chromium."""
from pathlib import Path
import argparse
from playwright.sync_api import sync_playwright
project = Path(__file__).resolve().parents[1]
root = project/"Logs"/"CloudmereUI"

def exercise(page,file,w,h,save=True):
    ident='solo' if file.suffix=='.html' and file.parent.name=='Builds' else 'linked'
    page.set_default_timeout(6000)
    page.set_viewport_size({'width':w,'height':h})
    page.emulate_media(reduced_motion='reduce')
    page.goto(file.as_uri(),wait_until='load',timeout=40000)
    page.wait_for_function("document.querySelector('.backdrop').naturalWidth>0")
    def snap(sel,suffix):
        if not save: return
        if sel=='view':page.screenshot(path=str(root/f"{ident}{w}{suffix}.jpg"),type='jpeg',quality=92)
        else:page.locator(sel).screenshot(path=str(root/f"{ident}{w}{suffix}.jpg"),type='jpeg',quality=92)
    def anchor(id):
        page.evaluate("id=>document.querySelector(id).scrollIntoView({behavior:'instant'})",id)
        page.wait_for_timeout(105)
    def checkimg(sel,full=False):
        page.locator(sel).first.scroll_into_view_if_needed()
        page.wait_for_function("s=>[...document.querySelectorAll(s)].every(e=>e.complete&&e.naturalWidth>0)",arg=sel)
        if full:
            page.locator(sel).first.click()
            assert page.locator('dialog img').is_visible()
            assert len(page.locator('#caption').inner_text())>=4
            page.keyboard.press("Escape")
            assert not page.locator('dialog').is_visible()
    def click(sel,index):
        b=page.locator(sel).nth(index)
        b.click()
        assert b.get_attribute('aria-pressed')=='true',(sel,index)
    assert page.evaluate("document.documentElement.scrollWidth<=innerWidth")
    assert page.locator('nav a').count()==6
    snap('view','Lake')
    for i in [1,2,3,0]:
        click('.time button',i)
        checkimg('.backdrop')
    page.locator('.watch').click()
    vid=page.locator("video")
    print(w,ident,'support',vid.evaluate("el=>el.canPlayType('video/mp4; codecs=\"avc1.4D401F,mp4a.40.2\"')"))
    page.wait_for_function("document.querySelector('video').readyState>1||document.querySelector('video').error!==null",timeout=15000)
    print('media',vid.evaluate("el=>[el.videoWidth,el.duration,el.error?.message]"))
    assert vid.evaluate("el=>!el.error && el.videoWidth===1280 && Math.abs(el.duration-36)<.1"), "H.264 playback required"
    if vid.is_visible():
        page.wait_for_function("document.querySelector('video').currentTime>.1")
        vid.evaluate("el=>el.currentTime=31.2")
        page.wait_for_function("document.querySelector('video').currentTime>31&&!document.querySelector('video').seeking")
        if w>1200: snap('view','Video')
    page.locator('#viewerForm button').click()
    assert vid.evaluate("el=>el.paused")
    page.locator('nav a[href="#atlas"]').click()
    page.wait_for_timeout(175)
    checkimg('.scene img')
    snap('#atlas','Atlas')
    for i in range(9):
        click(".tondo button",i)
        checkimg('.scene img',i==7)
    for i in range(4):
        click(".scene .rail button",i)
        checkimg('.scene img',i==1)
    anchor('#forest')
    for i in range(5):
        click('#forest .rail button',i)
        checkimg('#forest img')
        page.locator('#forest .switch').click()
        checkimg('#forest img')
        page.locator('#forest .switch').click()
        checkimg('#forest img')
        if i==2:snap('#forest','Faces')
    for sec in ('#forest','#studio'):
        anchor(sec)
        rng=page.locator(sec+' input[type=range]')
        rng.focus();rng.press('Home')
        assert rng.input_value()=='0'
        rng.press('End');assert rng.input_value()=='100'
        rng.press('ArrowLeft');assert rng.input_value()=='99'
        rng.fill('41')
    for i in range(3):
        click('#switches .rail button',i)
        checkimg('#switches img',i==0)
    for i in range(5):
        click('#studio .rail button',i)
        checkimg('#studio img')
        if i==1:snap('#studio','Falls')
    for group in ['#panels','#languages']:
        for i in range(page.locator(group+' button').count()):
            click(group+' button',i)
            checkimg('#wharf img',i==0)
            if i==2 and group=='#panels':snap('#wharf','Wharf')
    assert page.evaluate("document.documentElement.scrollWidth<=innerWidth")
    print('pass',w,file.name,page.evaluate("[...document.querySelectorAll('section')].map(e=>[e.id,e.offsetHeight])"))
if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("--offline", action="store_true", help="Test the self-contained file in Builds too")
    cli.add_argument("--screens", action="store_true", help="Save captures to Logs/CloudmereUI")
    args = cli.parse_args()
    if args.screens:
        root.mkdir(parents=True, exist_ok=True)
    runs = [("Docs/云栖泽游记.html", 1440, 900), ("Docs/云栖泽游记.html", 390, 844)]
    if args.offline:
        runs.append(("Builds/云栖泽-改版实景.html", 1280, 800))
    with sync_playwright() as auto:
        browser = auto.chromium.launch(headless=True, executable_path=auto.chromium.executable_path)
        errors = []
        try:
            for name, w, h in runs:
                page = browser.new_page()
                page.on("pageerror", lambda msg:errors.append(str(msg)[:170]))
                page.on("console", lambda msg:errors.append(msg.text[:170]) if msg.type=="error" else None)
                page.on("request", lambda req:errors.append(req.url[:150]) if req.url.startswith(("http:", "https:")) else None)
                try:
                    exercise(page, project/name, w, h, args.screens)
                finally:
                    page.close()
        finally:
            browser.close()
        assert not errors, errors[:4]
        print("CLOUDSEA UI PASS",len(runs),"displays")
