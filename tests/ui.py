from playwright.sync_api import sync_playwright
from pathlib import Path

b=dict(type=2,label='Sample',value='abc',icon='🔥',count=44,color='#dea344')
m={str(i):dict(b,label=str(i)) for i in [4097,4098,4099]}
s=dict(profiles={'A':m,'B':{'4097':b}},profile='A',theme='graphite',lang='ru',seq=0,last=0,age=900,device='mock',points={},sfx=False,obsPort=4455)
def handle(r):
 path=r.request.url.split('/')[-1]
 if path=='': return r.fulfill(body=Path('index.html').read_text(encoding='utf-8'),content_type='text/html')
 if r.request.method!='POST':return r.abort()
 data=r.request.post_data_json
 if path in ['order','move']:

  key,target=data['key'],data['target']
  keys=sorted(m,key=lambda k:m[k].get('position',0))
  if path=='order':
   i=keys.index(target);keys.remove(key);keys.insert(i,key)
  else:
   assert target not in m
   keys[keys.index(key)]=target;m[target]=m.pop(key)
  for i,k in enumerate(keys):m[k]['position']=i+1
 if path=='settings':s.update(data)
 return r.fulfill(json=dict(s,changed=True))
with sync_playwright() as pw:
 br=pw.chromium.launch(channel='chrome')
 p=br.new_page(viewport={'width':1220,'height':860});p.set_default_timeout(8000)
 errors=[];p.on('pageerror',lambda e:errors.append(str(e)))
 p.route('http://localhost/**',handle);p.goto('http://localhost/')
 l=p.locator
 l('.open').first.click();l('.change').click();caps=l('.move .cap')
 caps.nth(14).click();l('.toast').wait_for();assert len(m)==3
 caps.nth(5).click();l('.move').wait_for(state='hidden')
 assert '4097' not in m and next(a for a in m.values() if a['label']=='4097')['count']==44
 l('.grip').first.drag_to(l('.item').nth(2));p.wait_for_timeout(450)
 print(l('.item').evaluate_all('(rows)=>rows.map(r=>r.dataset.id)'))
 assert l('.item').first.get_attribute('data-id')=='4098'
 l('.grip').first.press('Alt+ArrowDown');p.wait_for_timeout(350)
 assert l('.item').first.get_attribute('data-id')=='4099'
 p.reload();assert l('.item').first.get_attribute('data-id')=='4099'
 l('.open').first.click();l('.change').click();l('.move').wait_for();s.update(seq=1,last=4161)
 l('.move').wait_for(state='hidden');assert m['4161']['label']=='4099'
 l('header button').last.click();l('.themes button').nth(1).click();p.keyboard.press('Escape');l('.overlay').wait_for(state='hidden')
 p.emulate_media(reduced_motion='reduce');assert l('.cap').first.evaluate('e=>getComputedStyle(e).transitionDuration')=='0s'
 assert not errors, errors
 print("MyDeck UI passed")
