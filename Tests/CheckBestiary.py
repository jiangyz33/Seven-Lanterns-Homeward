"""Exercise the self-contained viewer over file:// with Chromium, no HTTP requests."""
import argparse
from pathlib import Path
from playwright.sync_api import sync_playwright
from PackBestiary import KEYS, VIEWS, OUT, MATERIALS, PLATES, PLACES


def run(path, shots, software=True):
    problems,web = [],[]
    with sync_playwright() as pw:
        browser=pw.chromium.launch(headless=True,args=['--enable-unsafe-swiftshader']+
                                   (['--use-angle=swiftshader'] if software else []))
        page=browser.new_page(viewport={'width':1280,'height':800},device_scale_factor=1,has_touch=True)
        page.set_default_timeout(18000)
        page.on('pageerror',lambda e:problems.append(str(e)))
        page.on('console',lambda e:problems.append(e.text) if e.type=='error' else None)
        page.on('request',lambda e:web.append(e.url) if e.url.startswith(('http:','https:')) else None)
        def button(s):
            page.locator(s).click()
        def settled(k, mode='model'):
            page.wait_for_selector('#stage[data-current="'+k+'"][data-kind="'+mode+'"][aria-busy=false]')
            page.evaluate('() => new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(()=>done(true))))')
        def snap(name):
            if shots:
                shots.mkdir(parents=True,exist_ok=True)
                page.screenshot(path=str(shots/(name+'.png')),full_page=True,timeout=60000)
        page.goto(path.resolve().as_uri())
        settled('B1')
        assert page.evaluate("figures.map(f=>f.key)")==KEYS
        assert page.evaluate('document.querySelectorAll("[id]").length===new Set([...document.querySelectorAll("[id]")].map(el=>el.id)).size')
        assert page.locator('script[type="application/octet-stream"]:not([id^="data-field-"])').count()==2*len(KEYS)+len(MATERIALS)+len(PLATES)+len(PLACES)
        assert page.locator('script[id^="data-field-"]').count()==32
        snap('Model')
        button('#try')
        page.wait_for_selector('#field[open]')
        assert page.locator('#takes button').count()==16
        assert page.locator('#fieldName').text_content()=='鹿王俯冲'
        page.keyboard.press('ArrowLeft')
        assert page.locator('#fieldName').text_content()=='归昼日轮'
        page.keyboard.press('ArrowRight')
        assert page.locator('#fieldName').text_content()=='鹿王俯冲'
        for i in range(16):
            button('#takes button[data-take="'+str(i)+'"]')
            page.wait_for_function('''() => [$('#fieldOld'),$('#fieldNew')].every(el=>el.complete&&el.naturalWidth===1920&&el.naturalHeight===1080)''')
            assert page.locator('#takes button[aria-pressed=true]').count()==1
            if i in [6,7]:
                assert page.locator('#reveal').input_value()=='0'
            for n in (100,50,0):
                button('#fieldModes [data-pct="'+str(n)+'"]')
                assert int(page.locator('#reveal').input_value())==(72 if i==14 and n==50 else n)
                assert page.locator('#fieldRule').is_visible()==(n==50)
                if n==50 and i in (10,11):
                    snap('SwordGhost' if i==10 else 'DanceGhost')
                if n==50 and i in (14,15):
                    knob=page.locator('#fieldRule i').bounding_box()
                    frame=page.locator('#reveal').bounding_box()
                    assert knob['y']>frame['y']+frame['height']*.8
                    snap('Beacon' if i==14 else 'Sunrise')
        button('#takes [data-take="1"]')
        button('#fieldModes [data-pct="50"]')
        bb=page.locator('#reveal').bounding_box()
        page.mouse.move(bb['x']+bb['width']*.32,bb['y']+bb['height']*.44)
        page.mouse.down()
        page.mouse.move(bb['x']+bb['width']*.61,bb['y']+bb['height']*.49,steps=4)
        page.mouse.up()
        assert 59<=int(page.locator('#reveal').input_value())<=62
        page.keyboard.press('Home')
        assert page.locator('#reveal').input_value()=='0'
        button('#fieldModes [data-pct="50"]')
        snap('Combat')
        page.keyboard.press('Escape')
        assert page.locator('#field').is_hidden()
        settled('B1')

        button('[data-style="split"]')
        page.locator('#divider').focus()
        page.keyboard.press('ArrowLeft')
        assert page.evaluate('state.cut')==49
        b=page.locator('#divider').bounding_box()
        page.mouse.move(b['x']+24,b['y']+b['height']*.5)
        page.mouse.down();page.mouse.move(b['x']+155,b['y']+92,steps=4);page.mouse.up()
        assert 55<page.evaluate('state.cut')<76
        button('#line');button('#light')
        page.wait_for_function('() => state.wire && state.raking && canvas.dataset.pose.includes("/wire/side")')
        snap('Lines')
        box=page.locator('#stage').bounding_box()
        x,y=box['width']*.42,box['y']+box['height']*.5
        page.mouse.move(x,y);page.mouse.down();page.mouse.move(x-89,y-40,steps=6);page.mouse.up()
        assert abs(page.evaluate('state.angle')-36)>10 and page.evaluate('state.pitch')<0
        page.mouse.wheel(0,-454);page.wait_for_function('state.zoom>1.3')
        page.mouse.down(button='right');page.mouse.move(x-152,y,steps=4);page.mouse.up(button='right')
        assert abs(page.evaluate('state.x'))>6
        button('#reset');button('#rotate')
        page.wait_for_function("state.spin&&state.angle>37")
        button('#rotate')
        assert not page.evaluate("state.spin")
        button('#reset');button('[data-style="new"]')
        assert page.evaluate('state.zoom===1 && state.x===0 && state.pitch===7 && !state.wire && !state.raking')
        button('#help');page.wait_for_selector('dialog[open]');page.keyboard.press('Escape')
        page.wait_for_selector('dialog[open]',state='hidden')
        movement={'F2':406,'F4':290,'B1':1314,'B2':1074,'B3':5278,'B4':516,'B5':3447,
                  'B6':316,'B7':4505,'N0':840,'N6':2482}
        button('#sway')
        page.wait_for_function('() => state.phase>0.08 && state.sway')
        page.keyboard.press('m')
        stopped=page.evaluate('state.phase')
        page.wait_for_timeout(100)
        assert stopped>0 and page.evaluate('!state.sway && state.phase')==stopped
        button('#reset')
        assert page.evaluate('state.phase')==-1
        button('[data-style="old"]')
        assert page.locator('#sway').is_hidden()
        button('[data-style="new"]')
        for index,k in enumerate(KEYS):
            if index==0 or k[0]!=KEYS[index-1][0]:
                button('nav [data-group="'+k[0]+'"]')
            button('.entry[data-key="'+k+'"]')
            settled(k)
            assert page.locator('#scene').get_attribute('data-key')==k
            assert int(page.locator('#scene').get_attribute('data-moving'))==movement.get(k,0)
            assert page.locator('#sway').is_visible()==(k in movement)
            if k in movement:
                # Fixed-angle comparison. Read actual changed pixels, not the pressed state.
                changed=page.evaluate('''() => {
                  const gl=canvas.getContext('webgl2');
                  const W=canvas.width,H=canvas.height,old=state.angle;
                  state.angle=['N0','B2','N6'].includes(canvas.dataset.key)?151:39;
                  const grab=t=>{
                    state.phase=t;renderer.render();
                    const p=new Uint8Array(W*H*4);
                    gl.readPixels(0,0,W,H,gl.RGBA,gl.UNSIGNED_BYTE,p);
                    return p;
                  };
                  let frames=[],a=grab(-1);
                  for(let time of [.20,1.03,2.18]){
                    let changed=0,border=0;const b=grab(time);
                    for(let i=0;i<b.length;i+=4){
                      if(Math.abs(a[i]-b[i])+Math.abs(a[i+1]-b[i+1])+Math.abs(a[i+2]-b[i+2])>27)changed++;
                      if(b[i+3]){const j=i>>2;
                        if(j%W===0||j%W===W-1||j<W||j>=W*(H-1))border++}
                    }
                    frames.push([changed,border])
                  }
                  state.angle=old;state.phase=-1;renderer.render();return frames
                }''')
                assert max(z[0] for z in changed)>32 and not any(z[1] for z in changed),(k,changed)
            res=page.evaluate("""() => {
                const gl=canvas.getContext('webgl2'), rect=stage.getBoundingClientRect();
                const pairs=canvas.dataset.tris.split(',').map(Number);
                if(pairs.join()!==figures[state.idx].triangles.join()) return null;
                // Read all pixels in the same callback as draw, before the browser clears the buffer.
                renderer.render();
                const v=new Uint8Array(canvas.width*canvas.height*4);
                gl.readPixels(0,0,canvas.width,canvas.height,gl.RGBA,gl.UNSIGNED_BYTE,v);
                let seen=0,border=0;
                for(let i=3;i<v.length;i+=4)if(v[i]){seen++;const p=i>>2;
                   if(p%canvas.width===0||p%canvas.width===canvas.width-1||p<canvas.width||p>=v.length/4-canvas.width)border++}
                return {key:figures[state.idx].key,error:gl.getError(),seen,border}
            }""")
            assert res and res['key']==k and res['seen']>2400 and not res['error'] and not res['border'],res
        page.keyboard.press('ArrowRight');settled('B1')
        page.keyboard.press('ArrowLeft');settled('N6')
        button('nav [data-group="B"]');button('.entry[data-key="B7"]')
        button('#mode [data-kind="photo"]');settled('B7','photo')
        button('[data-style="split"]');button('[data-deg="90"]');settled('B7','photo')
        snap('Profile')
        assert page.locator('#line').is_hidden() and page.locator('#sway').is_hidden() and page.evaluate('state.angle')==90
        for k in KEYS:
            sizes=page.evaluate("""async key=>{const labels=[];
              for(const a of degs)for(const s of sides)labels.push(key+'_'+a+'_'+s);
              for(const s of sides)labels.push(key+'_scene_'+s);
              const images=await Promise.all(labels.map(photo));return images.map(el=>[el.width,el.height]);
            }""",k)
            assert sizes==[[1080,1080]]*(2*(len(VIEWS)+1)),k
        page.keyboard.press('5');settled('B7','photo')
        assert page.locator('#newImage').get_attribute('alt').endswith('180度')
        button('#mode [data-kind="place"]');settled('B7','place')
        assert page.locator('#angles').is_hidden() and page.locator('#once').is_visible()
        assert page.locator('#newImage').get_attribute('alt').endswith('关卡实景')
        snap('Chapter')
        page.keyboard.press('ArrowRight');settled('F1','place')
        page.keyboard.press('g');settled('F1','photo')
        assert page.locator('#angles').is_visible() and page.locator('#once').is_hidden()
        page.keyboard.press('ArrowLeft');settled('B7','photo')
        page.keyboard.press('g');settled('B7','place')
        page.keyboard.press('2');settled('B7','photo')
        assert page.locator('#newImage').get_attribute('alt').endswith('36度')
        button('[data-style="old"]');button('[data-style="new"]')
        button('#mode [data-kind="model"]');settled('B7')
        page.evaluate('()=>{Object.assign(state,{angle:47,pitch:12,zoom:1.5,x:19,y:-8});schedule()}')
        page.keyboard.press('g');settled('B7','place')
        assert page.evaluate('state.zoom===1&&state.x===0')
        page.keyboard.press('c')
        assert page.locator('#divider').is_visible()
        page.keyboard.press('c')
        page.keyboard.press('g');settled('B7')
        assert page.evaluate("state.angle===47&&state.pitch===12&&state.zoom===1.5&&state.x===19&&state.y===-8")
        button('[data-deg="36"]')
        for w,h in [(1440,900),(1024,720),(901,680),(820,1100),(390,844),(360,740),(320,675),(568,320),(844,390)]:
            page.set_viewport_size({'width':w,'height':h})
            page.wait_for_timeout(130)
            layout=page.evaluate("""() => {
              const rect=s=>$(s).getBoundingClientRect();
              return [document.documentElement.scrollWidth,
                 rect('#angles').right-rect('.versions').left,
                 rect('header').bottom-rect('#nameplate').top,
                 rect('#mode').right-rect('.actions').left,
                 rect('.mark').right-rect('#mode').left,
                 rect('.rail').bottom-rect('.versions').top,
                 rect('header').bottom-rect('.rail').top,
                 innerHeight<=510 ? rect('.versions').bottom-innerHeight : 0]
            }""")
            assert layout[0]<=w and max(layout[1:])<=0,(w,layout)
            if w in (1440,390):snap('Wide' if w==1440 else 'Mobile')
            button('#try')
            page.wait_for_selector('#field[open]')
            assert page.locator('#fieldName').text_content()=='归昼日轮'
            assert page.locator('#reveal').input_value()=='0'
            button('#takes [data-take="1"]')
            button('#fieldModes [data-pct="50"]')
            assert page.evaluate('''() => {
                const d=$('#field'), b=d.getBoundingClientRect(),
                    title=$('#fieldName').getBoundingClientRect(), modes=$('#fieldModes').getBoundingClientRect();
                return d.scrollWidth<=d.clientWidth+1&&b.left>=0&&b.right<=innerWidth+1
                    && (title.right<modes.left || title.bottom<modes.top)
                    && [...d.querySelectorAll('#takes button')].every(b=>b.scrollWidth<=b.clientWidth+1)
            }'''), (w,h)
            if w==390:snap('CombatPhone')
            button('#fieldClose')
            assert page.locator('#field').is_hidden()

        button('nav [data-group="S"]');button('.entry[data-key="S72"]')
        settled('S72')
        assert page.locator('.entry[aria-pressed=true]').count()==1
        for k,name in [('S22','巡矿卫长'),('S62','追雷骑士'),('S52','剑客分身')]:
            button('.entry[data-key="'+k+'"]')
            settled(k)
            button('#try')
            assert page.locator('#fieldName').text_content()==name
            button('#fieldClose')
        # Emulate a browser without 3D support. All original-camera views must remain usable.
        page.add_init_script("""const orig=HTMLCanvasElement.prototype.getContext;
            HTMLCanvasElement.prototype.getContext=function(k,...a){return k==='webgl2'?null:orig.call(this,k,...a)};""")
        page.reload()
        settled('B1','photo')
        assert page.locator('#mode [data-kind=model]').is_disabled()
        button('nav [data-group="N"]');settled('N0','photo')
        page.keyboard.press('g');settled('N0','place')
        page.keyboard.press('g');settled('N0','photo')
        button('[data-deg="138"]');settled('N0','photo')
        # Exercise touch dragging after the WebGL fallback, including small landscapes.
        cdp=page.context.new_cdp_session(page)
        for w,h in [(568,320),(640,360),(740,360),(844,390)]:
            page.set_viewport_size({'width':w,'height':h})
            page.locator('#try').tap()
            page.wait_for_selector('#field[open]')
            assert page.locator('#fieldName').text_content()=='衔火狐近身'
            for idx in range(16):
                page.locator('#takes button[data-take="'+str(idx)+'"]').tap()
                assert page.evaluate("""() => {
                    const d=$('#field'), a=$('#fieldshot').getBoundingClientRect(), r=$('#fieldModes').getBoundingClientRect();
                    return d.scrollHeight<=d.clientHeight+1 && d.scrollWidth<=d.clientWidth+1
                        && r.left>=a.right && a.width>260 && r.bottom<=innerHeight
                        && [...d.querySelectorAll('#takes button')].every(b=>b.scrollWidth<=b.clientWidth+1);
                }"""), (w,h,idx)
            page.locator('#takes [data-take="3"]').tap()
            box=page.locator('#reveal').bounding_box()
            for kind,x in [('touchStart',.13),('touchMove',.25),('touchMove',.44),('touchMove',.76),('touchEnd',0)]:
                touches=[{'x':box['x']+box['width']*x,'y':box['y']+box['height']*.55}] if x else []
                cdp.send('Input.dispatchTouchEvent',{'type':kind,'touchPoints':touches})
            page.wait_for_function("() => Math.abs(Number($('#reveal').value)-76)<=2",timeout=2000)
            if w==568:snap('CombatLandscape')
            page.locator('#fieldClose').tap()
        assert not web and not problems, (web, problems)
        browser.close()
    print('BESTIARY PASS models=38 pairedMeshes=76 fieldShots=32 UnityPhotos=380 scenePhotos=76 returnPose=1 angles=5 layouts=13 touchDrags=4 realEdges=1 fallback=1 web=0 sway=11 phaseChecks=33')


if __name__=='__main__':
    p=argparse.ArgumentParser(description=__doc__)
    p.add_argument('file',type=Path,nargs='?',default=OUT)
    p.add_argument('--shots',type=Path)
    p.add_argument('--native',action='store_true')
    opt=p.parse_args()
    run(opt.file,opt.shots,not opt.native)
