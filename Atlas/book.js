function jacket(){
 return `<div class="cover zoom" role="button" data-go="tocBig" aria-label="Увеличить содержание обложки" tabindex="0"><img src="${covers[g]}" alt="Физика. Между строк, ${ages[g]} классы"><div class="indexprint" aria-label="Содержание учебника"><div>Содержание</div><ol>${chapters.map((x,i)=>`<li><span>${codeOf(i)}</span> ${x[1]}</li>`).join('')}</ol></div></div>`
}
function warmup(flip=1){
 stage=-1;page='lesson';topic=0;ex=0;r.step=-1;r.basics=true;data.rec[g]=r;save()
 const c=preset(),a=c.redV,d=c.redD,dt=d/a
 const right=`<div class="row between"><b class="warm">Задание 1 · Один поезд</b><small>1 / 7</small></div><div class="track"><span class="on"></span>${'<span></span>'.repeat(6)}</div>${coach(8)}<h2>Сколько секунд до флажка?</h2>
 <p>Поезд едет равномерно. Это значит, что за каждую секунду он проходит одинаковый путь.</p>
 <p>До флажка <b>${d} м</b>. За одну секунду поезд проезжает <b>${a} м</b>.</p>
 <div class="equation">${g===0?'Считай отрезки по 2 м':'Время = путь ÷ скорость'}</div>
 ${entryForm('с','Время','solo')}<div id="fb" role="status"></div>
 <div class="foot">${btn('‹ К карте','map','ghost')}</div>`
 spread(`${tag('Алматы · 1.1 · '+ch()[1])}<h2>Путь и скорость</h2><p>Проследи за красным поездом. Каждая метка на рельсах — путь за секунду.</p><div id="sim" class="sim"></div><div class="row between"><b class="clock" id="time">0 с</b>${btn('▶ Посмотреть движение','watch','light')}</div><div id="meter" class="muted" aria-live="polite">Поезд на старте</div>`,right,flip,8)
 const svgEl=$('sim')
 sim=trainArt(svgEl,{...c,blueD:0,blueV:1,delay:0})
 const svg=svgEl.querySelector('svg')
 for(let key of ['cart','gap','metres'])svg.querySelectorAll('[data-'+key+']')[1].style.display='none'
 const layer=document.createElementNS('http://www.w3.org/2000/svg','g')
 layer.innerHTML=Array.from({length:dt+1},(_,i)=>`<path d="M${205+390*i/dt} 372v14" stroke="#163968" stroke-width="4"/>`).join('')
 svg.append(layer)
 const seek=t=>{
   sim.seek(t)
   const end=t>=dt
   $('time').textContent=num(t)+' с'
   $('meter').textContent='Пройдено '+num(a*t)+' м из '+d+' м'
   svg.setAttribute('aria-label','Красный поезд. Скорость '+a+' м/с. До флажка '+num(d-t*a)+' м.')
   if(end){playing=false;document.querySelector('[data-go=watch]').textContent='↻ Ещё раз'}
 }
 seek(0);trainPen()
 document.querySelector('[data-go=watch]').onclick=()=>{
   if(playing)return
   playing=true;sound.pause();localSound();document.querySelector('[data-go=watch]').textContent='Поезд едет…'
   const start=performance.now()
   function frame(now){
     let t=(data.slow||matchMedia('(prefers-reduced-motion: reduce)').matches)?dt:Math.min(dt,(now-start)/1000)
     seek(t);if(t<dt)raf=requestAnimationFrame(frame)
   }
   raf=requestAnimationFrame(frame)
 }
}
function soloCheck(){
 const v=value();if(v===null)return
 const c=preset(),dt=c.redD/c.redV
 if(v!==dt){
  voice(13)
  $('fb').innerHTML=note(`За ${num(v)} с при такой скорости поезд прошёл бы ${num(c.redV*v)} м. До флажка ${c.redD} м. Попробуй ${v>dt?'меньшее':'большее'} время.`)
  return
 }
 voice(14)
 $('fb').innerHTML=note(`<b>Верно!</b> ${c.redD} м ÷ ${c.redV} м/с = ${dt} с.`)+btn('Добавить второй поезд →','forward','hot')
}
function backToStart(){ r={trials:[],speed:preset().blueV,basics:true};warmup(1) }
function firstTrial(){return {...preset(),delay:0}}

const app=document.getElementById('app'),dlg=document.querySelector('dialog'),$=s=>document.getElementById(s),ages=['5–6','7–8','9–10'],steps=['Наблюдение','Объяснение и теория','Практика','Работа над ошибками','Повторение','Заключение']
const demoGrade = new URLSearchParams(location.search).get('demo')
const demoMode = ['0','1','2'].includes(demoGrade)
const storageKey = demoMode ? 'atlas-demo-apple-3' : 'atlas-kz-editions-3'
let data={grade:1,audio:true,rate:1,slow:false,marks:[{},{},{}],rec:[null,null,null]},persist=true
try{let newer=localStorage.getItem(storageKey)
if(newer)Object.assign(data,JSON.parse(newer))
else if(!demoMode){let prev=JSON.parse(localStorage.getItem('phyKZ_v3')||'{}')
for(let key of ['grade','audio','rate','slow','rec'])if(prev[key]!==undefined)data[key]=prev[key]
for(let j=0;j<3;j++)if(prev.marks?.[j]?.['0-0'])data.marks[j]['0-0']=true}
}catch{}
let g=data.grade,topic=0,stage=0,ex=0,page='home',r={},raf=0,playing=false,sim,sound=new Audio()
for(let i=0;i<3;i++){let t=data.rec[i];if(t&&!t.basics){data.rec[i]={step:-1,basics:true,trials:[]}}}
const save=()=>{try{localStorage.setItem(storageKey,JSON.stringify(data))}catch{persist=false}}
const num=x=>Number(x.toFixed(2)).toString().replace('.',','),ch=()=>chapters[topic],task=()=>ch()[9][ex],mark=(t,i)=>data.marks[g][t+'-'+i],count=t=>chapters[t][9].filter((_,i)=>mark(t,i)).length,total=()=>Object.keys(data.marks[g]).length
const preset=()=>[{redD:4,blueD:6,redV:2,blueV:2,delay:0},{redD:6,blueD:10,redV:3,blueV:4,delay:0},{redD:12,blueD:15,redV:3,blueV:4,delay:1}][g]
const times=c=>[c.redD/c.redV,c.delay+c.blueD/c.blueV]


const btn=(s,cmd,cls='')=>`<button type="button" class="${cls}" data-go="${cmd}">${s}</button>`,tag=s=>`<div class="rubric">${s}</div>`,note=s=>`<div class="note">${s}</div>`
const coach=i=>`<div class="coach"><img src="${teacher}" alt=""><div><strong>Айгуль</strong><small>Учитель физики</small></div>${btn('▷ Слушать','voice:'+i,'ghost')}</div>`
function voice(i,force=false){
 sound.pause();if(!data.audio&&!force)return
 sound.src=audio[i];sound.playbackRate=data.rate;sound.play().catch(()=>{})
}
function stop(){playing3=false;cancelAnimationFrame(frame3);cancelAnimationFrame(raf);playing=false;sound.pause()}
function home(){
 stop();page='home';document.body.dataset.grade=g
 app.innerHTML=`<div class="home">${jacket()}<div class="menu"><div class="star">✦ &nbsp; Между строк &nbsp; ✦</div><h1>Физика в пути</h1><p><span class="courseTitle">${roles[g]} · ${ages[g]} классы</span>${["Наблюдай за движением, светом и звуком. Проверь догадку в опыте.","Измеряй силы и давление. Исследуй нагрев, цепи и зеркала.","Строй графики движения. Исследуй орбиты, волны и тепловые машины."][g]}</p><p style="margin:6px 0 8px;font-size:16px">Выбери класс</p><div class="grade">${ages.map((x,i)=>`<button aria-pressed="${i==g}" class="${i==g?'on':''}" data-go="grade:${i}">${x}</button>`).join('')}</div>${btn('Начать &nbsp; →','intro','hot')}${(total()||data.rec[g])?btn('Продолжить · '+total()+' из 40','resume','light'):''}${btn('Быстрый старт · Апорт в корзину','demoApple','light demoApple')}${Workshop.launcher('hall','Игровой зал')}<div class="row" style="margin-top:12px">${btn('Гайд','help','light')}${btn('Настройки','settings','light')}</div></div></div>`
}
function spread(left,right,flip=1,auto=-1){
 stop();document.body.dataset.grade=g
 app.innerHTML=`<nav class="top"><div class="row">${btn('‹ Обложка','home','ghost')}${Workshop.launcher('hall','Игровой зал')}</div><div class="row">${page!='map'?btn('Карта','map','light'):''}<select id="grade" aria-label="Класс">${ages.map((x,i)=>`<option value="${i}" ${g==i?'selected':''}>${x} класс</option>`)}</select>${btn('Гайд','help','ghost')}${btn('Настройки','settings','ghost')}</div></nav><article class="book"><section class="page ${page=='intro'?'center':''}">${left}</section><section class="page right ${page=='intro'?'center':''}" id="right">${right}</section>${!data.slow&&flip?`<div class="flip ${flip==2?'open':flip<0?'rev':''}">${flip==2?jacket():''}</div>`:''}</article>`
 const f=app.querySelector('.flip');if(f)f.onanimationend=()=>f.remove()
 if(auto>=0)voice(auto)
 if(flip)window.scrollTo(0,0)
}
function intro(){
 page='intro'
 spread(`${tag('Введение')}<div class="teacher"><img src="${teacher}" alt="Учитель Айгуль и Клякса"></div><div class="foot">Между строк &nbsp; • &nbsp; ${ages[g]} класс</div>`,
 `<h1>Поехали?</h1><p class="talk">${lines[0]}</p><div class="row between">${btn('▷ Повторить','voice:0','ghost')}${btn('К карте путешествия →','start','hot')}</div>`,2,0)
}
function dialogPage(mode){
 let html=mode=='settings'?`<h2>Настройки</h2><label><input id="vol" type="checkbox" ${data.audio?'checked':''}> Озвучка и звуки</label><label>Темп голоса <select id="rate">${[0.9,1,1.1,1.25].map(x=>`<option value="${x}" ${data.rate==x?'selected':''}>${num(x)}×</option>`)}</select></label><label><input type="checkbox" id="slow" ${data.slow?'checked':''}> Уменьшить движение</label>${btn('▷ Проверить голос','voice:0','ghost')}<p class="muted">Сменить класс можно вверху книги. У каждого класса свои отметки.</p>`:
 `<h2>Как играть</h2><p>В учебнике решай задачи и делай прогнозы. После решения задач с продолжением нажми кнопку «Новые условия · 3D». В игровом зале проходи уровни, собирай звёзды и открывай артефакты. Для каждого класса они сохраняются отдельно.</p><p>На этапе «Встретьтесь у флажка» можно провести заезд в 3D. Подбери скорость, дойди до двери справа и вернись к разбору в книге.</p><p>Начни с Алматы и нажми «Два поезда». Сначала посчитай время для одного поезда. Затем сравни два поезда с одновременным стартом. После этого подбери скорость и объясни результат.</p><p>Нажми на число и введи новое или используй кнопки «−» и «+». Enter запускает опыт или проверку ответа.</p><p>Нарисуй прогноз в «Черновике». На каждом виде можно оставить свой рисунок. В разделе «Что, если?» ползунок меняет отдельный опыт, а условие задачи остаётся прежним. Можно выбрать любую остановку. В каждой теме пять заданий. После пяти отметок получишь артефакт.</p><p>${persist?'Отметки хранятся в этом браузере.':'Отметки действуют до закрытия страницы.'}</p><details><summary>Об этом издании и местах</summary><p>Прототип игровой книги. «Два поезда» — урок из семи этапов. На остальных страницах включи «Карандаш» или «Стрелка», сделай прогноз и нажми «Пуск». Фиолетовый след останется. Можно ставить опыт на паузу, менять темп и двигать ползунок. График строится по мере прохождения опыта. Для 9–10 классов после расчёта нужно объяснить вывод. Каждый класс открывает свой набор тем. Темы подобраны по мотивам школьных программ Казахстана. Это авторский практикум, без полного охвата программы. География вдохновлена реальными местами. Декорации, числа и истории придуманы. Маршрут условный.</p><p>Рисунки созданы с помощью ImageGen. Черновая озвучка — Silero, Ксения.</p>${refs.map(([name,url])=>`<a href="${url}" target="_blank" rel="noopener noreferrer">${name}</a>`).join('')}</details>`
 dlg.innerHTML=html+`<div class="row nav">${btn('К книге','close','hot')}</div>`;dlg.showModal()
}


function atlas(){
return `<svg class="map" viewBox="0 0 995 555" aria-label="Карта путешествия по Казахстану">
<defs><pattern width="30" height="30" id="grid" patternUnits="userSpaceOnUse"><path d="M30 0H0V30" fill="none" stroke="#456585" opacity=".11"/></pattern><pattern id="waves" width="28" height="11" patternUnits="userSpaceOnUse"><path d="M0 5q7 6 14 0t14 0" stroke="#6c9eb4" stroke-width="2" fill="none"/></pattern><path id="land" d="${land}"/></defs>
<path d="M50 317Q116 360 152 313L221 315L201 394L165 426L217 485L134 516L38 450Z" fill="url(#waves)"/>
<use href="#land" stroke="#dbbf87" stroke-width="7" fill="#e3c784" transform="translate(1 6)"/>
<use href="#land" stroke="#173c63" stroke-width="3.5" fill="#eee4bf"/><use href="#land" fill="url(#grid)"/>
<path d="M610 323L643 321L699 300L744 302L692 311L642 339L608 351Z M365 337l19-20 1 25-10 15Z" fill="#71adbb"/>
<path class="route" d="M705 429Q664 384 664 317T624 226L590 184L566 124Q281 117 164 416Q256 324 419 355Q456 385 523 427Q620 384 705 429"/>
<g fill="#748d93" stroke="#305375" stroke-width="2">${[[802,242],[862,267],[761,380],[315,226],[484,114]].map(([x,y])=>`<g transform="translate(${x} ${y})"><path d="M-40 13L-2 -28L26 13ZM2 13L24 -14L48 13Z"/><path fill="#fff8e7" d="M-18 -10L-2 -28L9 -12L1 -16L-3 -10L-7 -14Z"/></g>`).join('')}</g>
<text class="sea" x="14" y="475">Каспий</text><g transform="translate(145 82)"><circle fill="none" stroke="#16345e" stroke-width="2" r="33"/><path d="M0 -51L9 -8L47 0L8 8L0 51L-8 7L-47 0L-9 -9Z" fill="#204776"/><path d="M0 -51L9 -8L0 0Z" fill="#c74730"/><text y="-55" text-anchor="middle" font-size="22">С</text></g>
${chapters.map(([city,sub,pr,x,y,dx,dy],i)=>`<g role="button" aria-label="${city}, ${sub}" tabindex="0" data-go="city:${i}" class="spot ${i==topic?'current':''}" transform="translate(${x} ${y})"><rect x="${dx<0?dx-145:-25}" y="${Math.min(-24,dy-26)}" width="${Math.abs(dx)+170}" height="${Math.max(24,dy+10)-Math.min(-24,dy-26)}" fill="transparent" pointer-events="all"/><circle r="26" fill="transparent"/><circle r="${i==topic?23:18}" fill="${i==topic?'#c84a2d':count(i)==5?'#16604f':'#163968'}" stroke="#fff8df" stroke-width="3"/><text x="${dx}" y="${dy}" text-anchor="${dx<0?'end':'start'}">${city}</text><text text-anchor="middle" style="fill:white;stroke:none;font:bold 20px Arial" y="7">${count(i)==5?'✓':i+1}</text></g>`).join('')}</svg>`
}
function mapPage(flip=1){
 page='map';const [city,sub,pr,,,,,theory,info,tasks]=ch()
 spread(`${tag(roles[g]+' · '+ages[g]+' класс')}<h2>Путешествие по Казахстану</h2>${atlas()}<div class="foot"><div class="row between"><b>${total()} из 40 опытов</b><span>${chapters.filter((_,i)=>count(i)==5).length} из 8 артефактов</span></div><progress value="${total()}" max="40"></progress><div class="row between">${btn('‹ Введение','intro','ghost')}${btn('Оглавление','contents','ghost')}</div></div>`,
 `${tag('Урок '+codeOf(topic)+' · '+sub)}<h1>${city}</h1><p>${info}</p><div>${tasks.map(([name,place],i)=>`<button class="lessonItem ${mark(topic,i)?'done':(i==0&&topic==0?'active':'')}" data-go="task:${i}"><span>${mark(topic,i)?'✓':'0'+(i+1)}</span><span><b>${name}</b><small>${place}</small></span><i>${Practice.badge(i)}</i></button>`).join('')}</div>${Workshop.chapterLink()}<div class="foot"><b>${count(topic)===5?'Получен':'Артефакт'} · ${pr}</b> &nbsp; ${count(topic)}/5<div class="row between">${btn('‹ Назад','prev','ghost')}${btn('Следующая тема ›','next','ghost')}</div></div>`,flip)
}
function contents(){
 page='contents'; const items=chapters.map(([city,sub],i)=>`<button class="lessonItem" data-go="c:${i}"><span>${codeOf(i)}</span><span><b>${sub}</b><small>${city}</small></span><i>${count(i)}/5</i></button>`)
 spread(`${tag('Раздел 1')}<h2>${sections[g][0]}</h2>${items.slice(0,4).join('')}`,`${tag('Раздел 2')}<h2>${sections[g][1]}</h2>${items.slice(4).join('')}${btn('К путешествию','map','ghost')}`)
}
function finishMark(){data.marks[g][topic+'-'+ex]=true;save()}
function entryForm(unit,label,action){
 return `<form class="row stepper" data-submit="${action}"><label for="value">${label}</label><input id="value" type="text" inputmode="decimal" autocomplete="off" style="max-width:110px"> ${unit} <button class="hot">Проверить</button></form>`
}
function value(){
 const s=$('value').value.trim().replace(',','.')
 if(!/^-?(?:\d+\.?\d*|\.\d+)$/.test(s)||!Number.isFinite(+s)){$('fb').innerHTML=note('Введи число без единицы измерения.');return null}
 return Number(s)
}


function goStep(n,flip=1){
 if(n<0)return warmup(flip)
 stage=n;page='lesson';topic=0;ex=0
 r.step=n;data.rec[g]=r;save()
 const c=n===0?firstTrial():preset()
 let left=tag('Алматы · 1.1 · '+ch()[1])+'<h2>Два поезда</h2>',right=`<div class="row between"><b class="warm">${n===0?'Задание 2 · Общий старт':n===1&&g===2?'Задание 3 · Старт с задержкой':steps[n]}</b><small>${n+2} / 7</small></div><div class="track"><span class="on"></span>${steps.map((_,i)=>`<span class="${i<=n?'on':''}"></span>`).join('')}</div>`
 const opt=arr=>`<div class="col">${arr.map((s,i)=>btn(s,'pick:'+i,'pick')).join('')}</div><div id="fb" aria-live="polite"></div>`
 const baseTimes=times(c),result=times(firstTrial())[0]<times(firstTrial())[1]?0:1
 const introData=`До флажка красному ${c.redD} м, синему ${c.blueD} м. ${c.delay?'Теперь синий стартует на 1 с позже красного.':'Они стартуют одновременно.'} Оба движутся равномерно.`
 if(n<=3){
 left+=`<p>${introData}</p><div class="sim" id="sim"></div><div class="row between"><span class="clock" id="time">0 с</span><span id="clockText" class="muted">Время от старта красного</span></div>`
 }
 if(n==0) right+=`${coach(9)}<h2>Кто будет первым?</h2><p>Красный едет ${c.redV} м/с, синий — ${c.blueV} м/с. Сделай прогноз. Ошибаться здесь можно.</p>${opt(['Красный','Синий','Приедут вместе'])}`
 if(n==1){
 left+=`<div class="foot">${g==2?graph(c):timeline(c)}</div>`
 right+=coach(g+1)+`<h2>${['Шаги длиной в секунду','Сравни время в пути','У каждого свои часы'][g]}</h2><p>${['Скорость 2 м/с означает, что поезд за каждую секунду проходит 2 метра. За две секунды получаются два шага по 2 метра.','При постоянной скорости путь равен скорости, умноженной на время. Чтобы найти время, раздели путь на скорость.','В прошлом заезде синий был у флага через 3,75 с. Теперь он ждёт секунду и при той же скорости прибудет через 4,75 с. Ноль координаты — у старта красного. У синего координата убывает. Горизонтальный участок означает ожидание. Момент прибытия равен времени старта плюс время движения.'][g]}</p><p class="equation">${['2 м + 2 м = 4 м','s = v · t &nbsp; &nbsp; t = s / v','x₁ = 3t<br>x₂ = 27 − 4 · max(0, t − 1)'][g]}</p>
 <p>${['Сколько секунд нужно синему, чтобы пройти 6 м со скоростью 2 м/с?','Когда красный уже у цели, синему осталось ещё 2 м. Сколько секунд займёт весь путь синего в 10 м при скорости 4 м/с?','Красный пройдёт 12 м за 4 с. Сколько секунд останется синему на движение, чтобы прибыть одновременно?'][g]}</p>${entryForm('с','Время','number')}<div id="fb" aria-live="polite"></div>`
 }
 if(n==2){
 right+=coach(4)+`<h2>Встретьтесь у флажка</h2><p>${['Меняй скорость синего так, чтобы ему хватило ровно двух секунд.','Красный доберётся за 2 с. Выбери скорость, при которой синий за это же время пройдёт свои 10 м.','Старт синего задержан на 1 с. Подбери скорость так, чтобы поезда одновременно встретились в точке 12 м.'][g]}</p>
 <label for="speed"><b>Скорость синего, м/с</b></label>
 <form data-submit="run" class="row stepper">${btn('−','minus')}<input id="speed" type="number" min="1" max="8" step="${g==0?1:0.5}" value="${r.speed||c.blueV}" required>${btn('+','plus')}<button class="hot" id="startTrial">Пуск ▶</button></form><p class="muted">От 1 до 8 м/с &nbsp;·&nbsp; шаг ${g==0?'1':'0,5'} м/с</p><div id="fb" aria-live="polite"></div>${Workshop.launcher('trains','Пройти заезд в 3D')}<div id="history"></div>`
 }
 if(n==3){
 const bad=r.trials.find(z=>!z.win)||calc(c)
 left+=`<div class="foot">${g===2?graph({...c,blueV:bad.v}):timeline({...c,blueV:bad.v})}</div>`
 right+=coach(5)+`<h2>Где разошлись поезда?</h2><p>${comment(bad)}</p><p>В удачном заезде синий ехал ${num(r.trials.find(z=>z.win)?.v ?? (g===0?3:5))} м/с. Почему поезда прибыли вместе?</p>${opt(['Нужно просто выбрать самую большую скорость.',g===2?'Нужно сравнить время старта плюс время движения для каждого.':'При общем старте нужно разделить каждый путь на свою скорость и получить одинаковое время.','Если скорости равны, поезда обязательно прибудут вместе.'])}`
 }
 if(n==4){
 left=tag('Алматы · Кок-Тобе')+'<h2>Новый маршрут</h2>'+cable()+`<p class="muted">Условная модель канатной дороги. Движение равномерное, длина дана вдоль троса.</p>`
 right+=coach(6)+`<h2>Кабинка в пути</h2><p>${['За каждую секунду кабинка проходит 3 м. Сколько метров она пройдёт за 4 с?','Кабинка проходит 90 м за 30 с. Какова её скорость в метрах в секунду?','От сигнала до прибытия кабинки прошло 32 с. Первые 2 с кабинка стояла, затем прошла 120 м. Какова скорость во время движения?'][g]}</p>${entryForm(g===0?'м':'м/с',g===0?'Путь':'Скорость','number')}<div id="fb" aria-live="polite"></div>`
 }
 if(n==5){
 left=tag('Страница наблюдений')+`<h2>Твой первый опыт</h2><p>Твой прогноз для одновременного старта — ${['красный приедет первым','синий приедет первым','поезда приедут вместе'][r.predict]}. ${r.predict==result?'Опыт подтвердил прогноз.':'В опыте оказалось иначе.'}</p>${g===2?'<p>Затем синий стартовал на секунду позже. Ниже — заезды с задержкой.</p>':''}${historyTable(r.trials)}<p>Красный финиширует за ${num(baseTimes[0])} с от сигнала. ${g==2?'Синий ждёт 1 с, затем едет 3 с.':''}</p><p class="equation">${c.blueD} м ÷ ${g==2?3:num(baseTimes[0])} с = ${g==0?3:5} м/с</p>`
 right+=`<h2>Проверка идеи</h2><p>${['За секунду поезд проходит 3 м. Что будет с путём, если он будет ехать вдвое дольше с той же скоростью?','Два поезда одновременно выехали к флажку. Первому ехать вдвое дальше. Как им прибыть вместе?','Один поезд прошёл 30 м за 6 с. Другой должен пройти те же 30 м, но стартует на 1 с позже. Как он успеет одновременно с первым?'][g]}</p>${opt([['Путь удвоится.','Путь не изменится.','Путь уменьшится вдвое.'],['Оставить одинаковую скорость.','Первый поезд должен ехать вдвое медленнее.','Первый поезд должен ехать вдвое быстрее.'],['Ехать со скоростью 6 м/с.','Ехать со скоростью 5 м/с.','Ехать со скоростью 4 м/с.']][g])}`
 }
 right+=`<div class="foot">${btn('‹ Предыдущая страница','back','ghost')}</div>`
 spread(left,right,flip,[9,g+1,4,5,6,-1][n])
 if(n<=3){
 const actual={...c,blueV:n==2?r.speed||c.blueV:n==3?(r.trials.find(t=>!t.win)||calc(c)).v:c.blueV}
 sim=trainArt($('sim'),actual);trainPen()
 if(n==1||n==3){const t=Math.min(...times(actual));sim.seek(t);$('time').textContent=num(t)+' с';$('clockText').textContent='Первое прибытие'}
 if(n==2)$('history').innerHTML=historyTable(r.trials)
 }
}
function cable(){
 return `<svg viewBox="0 0 500 330" role="img" aria-label="Кабинка поднимается к Кок-Тобе"><rect width="500" height="310" fill="#cce3df" rx="8"/><circle cx="105" cy="73" r="43" fill="#f8bd47"/><path d="M0 226L107 150L156 190L239 93L338 187L395 138L500 230V310H0Z" fill="#6592b0"/><path d="M190 150L239 93L310 161L248 135L230 149L222 130Z" fill="#fff8e7"/><path d="M0 273Q155 210 264 232Q445 177 500 128V310H0Z" fill="#316785"/><path d="M0 310L141 265L208 279L500 183V310Z" fill="#16416a"/><path stroke="#14315a" stroke-width="4" d="M0 187L500 32M227 116V152"/><g transform="translate(183 148)" stroke="#142f5c" stroke-width="3"><rect width="90" height="67" rx="15" fill="#d74a31"/><path fill="#fff5d5" d="M10 13H80V42H10Z"/><path d="M44 13V42"/></g><text x="250" y="297" text-anchor="middle" fill="#fff" font-size="22">${['3 м/с  ·  4 с','90 м  ·  30 с','120 м  ·  ожидание 2 с'][g]}</text></svg>`
}
function graph(c){
 const t=times(c)[1],x=v=>42+v*400/Math.max(5,t),y=v=>155-v*4.7
 return `<svg class="plotgraph" viewBox="0 0 490 200" style="width:100%" role="img" aria-label="График координат поездов от времени"><path d="M42 12V155H462" fill="none" stroke="#444"/><path d="M42 ${y(12)}H455" stroke="#997940" stroke-dasharray="6 4"/><path d="M42 155L${x(4)} ${y(12)}" stroke="#b33d30" stroke-width="4"/><path d="M42 ${y(27)}H${x(1)}L${x(t)} ${y(12)}" fill="none" stroke="#095b92" stroke-width="4"/><g font-size="15" fill="#142f5c"><text x="45" y="16">x, м</text><text x="441" y="176">t, с</text>${[27,12,0].map(v=>`<text x="16" y="${y(v)+5}">${v}</text>`).join('')}${[0,1,2,3,4].map(v=>`<text x="${x(v)-4}" y="175">${v}</text>`).join('')}</g></svg>`
}
function timeline(c){
 return `<table><thead><tr><th>Пройдено</th><th>Старт</th><th>1 с</th><th>2 с</th></tr></thead><tbody>${[c.redV,c.blueV].map((v,i)=>`<tr><th style="color:${i?'#165893':'#b63e22'}">${i?'Синий':'Красный'}</th><td>0 м</td><td>${num(Math.min(v,i?c.blueD:c.redD))} м</td><td>${num(Math.min(v*2,i?c.blueD:c.redD))} м</td></tr>`).join('')}</tbody></table>`
}


function calc(c){
 const [a,b]=times(c),t=Math.min(a,b)
 return {v:c.blueV,a,b,t,win:Math.abs(a-b)<1e-7,dist:a<b?c.blueD-c.blueV*Math.max(0,t-c.delay):c.redD-c.redV*t}
}
function comment(z){
 if(z.win)return 'Вместе! Оба у флажка через '+num(z.t)+' с после сигнала.'
 return `Скорость синего — ${num(z.v)} м/с. Через ${num(z.t)} с первым прибыл ${z.a<z.b?'красный':'синий'}. ${z.a<z.b?'Синему':'Красному'} осталось ${num(z.dist)} м.`
}
function historyTable(rows){
 return `<table><tr><th>Скорость синего</th><th>Красный у цели</th><th>Синий у цели</th></tr>${rows.slice(-4).map(z=>`<tr class="${z.win?'good':''}"><td>${num(z.v)} м/с</td><td>${num(z.a)} с</td><td>${num(z.b)} с ${z.win?'✓':''}</td></tr>`).join('')}</table><small>Моменты прибытия по расчёту от общего старта. Время округлено до сотых.</small>`
}
function run(i){
 if(playing)return
 const first=stage===0,c=first?firstTrial():preset()
 if(first)r.predict=i
 else {c.blueV=$('speed').valueAsNumber;r.speed=c.blueV}
 sim=trainArt($('sim'),c)
 const z=calc(c);playing=true;sound.pause();localSound()
 const targets=[...app.querySelectorAll('.pick,.stepper button,#speed')]
 targets.forEach(b=>b.disabled=true)
 $('fb').innerHTML=''
 const start=performance.now()
 function frame(now){
 const t=data.slow||matchMedia('(prefers-reduced-motion: reduce)').matches?z.t:Math.min(z.t,(now-start)/1000)
 sim.seek(t);$('time').textContent=num(t)+' с'
 if(t<z.t){raf=requestAnimationFrame(frame);return}
 playing=false;$('clockText').textContent='Первое прибытие';targets.forEach(b=>b.disabled=false)
 if(first){
 r.trials=g===2?[]:[z];r.speed=c.blueV
 $('fb').innerHTML=note((i===(z.a<z.b?0:1)?'Прогноз верный. ':'Посмотри на расстояния. ')+comment(z))+btn(g===2?'К третьему заданию →':'Почему так? →','forward','hot')
 } else {
 voice(z.win?10:z.a<z.b?11:12);if(r.trials.at(-1)?.v!==z.v)r.trials.push(z);$('history').innerHTML=historyTable(r.trials)
 $('fb').innerHTML=note(comment(z)+(z.win?'':z.a<z.b?' Увеличь скорость синего.':' Попробуй уменьшить скорость синего.'))+(z.win?btn('Разобрать опыт →','forward','hot'):btn('К объяснению','back','ghost'))
 }
 save()
 }
 raf=requestAnimationFrame(frame)
}
function pick(i,el){
 if(stage==0){app.querySelectorAll('.pick').forEach(b=>b.classList.remove('hit'));el.classList.add('hit');run(i);return}
 let yes=i===(stage==3?1:[0,2,0][g])
 el.classList.add(yes?'hit':'miss')
 if(!yes){$('fb').innerHTML=note(stage==3?(i==0?'Попробуй представить, что синий приедет слишком рано. Нужна встреча, а не рекорд.':'Одинаковая скорость не компенсирует разницу расстояний.') :['Сравни путь за 1 с и за 2 с.','За каждую секунду первому нужно преодолеть больше метров.','Сколько секунд второй поезд фактически движется? Раздели 30 м на это время.'][g]);return}
 app.querySelectorAll('.pick').forEach(b=>b.disabled=true)
 if(stage==3){$('fb').innerHTML=note(['При 3 м/с синий пройдёт 6 м за те же 2 с, что красный потратит на 4 м.','Равенство времени можно проверить прямо по данным. 6 ÷ 3 = 10 ÷ 5 = 2 с.','Красный прибывает через 4 с. Синий ждёт 1 с и едет 15 ÷ 5 = 3 с. Моменты прибытия совпадают.'][g])+btn('Новый маршрут →','forward','hot');return}
 finishMark();data.rec[g]=null;save();voice(7)
 $('fb').innerHTML=`<div class="stamp">Алматы · Опыт пройден ✓</div><p>${['При той же скорости за двойное время поезд пройдёт двойной путь.','Вдвое больший путь за то же время требует вдвое большей скорости.','Второй успевает проехать 30 м за 5 с. Это 6 м/с.'][g]}</p><div class="row">${btn('На карту','map','hot')}${btn('Следующий опыт','advance')}</div>`
}
function number(){
 const v=value();if(v===null)return
 const first=stage==1,expected=(first?[3,2.5,3]:[12,3,4])[g]
 const why=first?['За три секунды это 2 + 2 + 2 = 6 м.','10 м ÷ 4 м/с = 2,5 с. Это на полсекунды дольше, чем у красного.','Из 4 с вычитаем 1 с ожидания. Остаются 3 с.']:['3 × 4 = 12 м.','90 м ÷ 30 с = 3 м/с.','Кабинка двигалась 32 − 2 = 30 с. Значит, скорость равна 120 ÷ 30 = 4 м/с.']
 const help=first?['Отметь 2, 4 и 6 метров. Сколько шагов получилось?','Время в секундах равно пути в метрах, делённому на скорость в м/с.','Не забудь о секунде ожидания.']:['Нужно сложить четыре отрезка по 3 м.','Сколько метров приходится на одну секунду?','Считай только те секунды, когда кабинка двигалась.']
 $('fb').innerHTML=v==expected?note('<b>Верно.</b> '+why[g])+btn(first?'К поездам →':'Подвести итог →','forward','hot'):note(help[g])
}
function begin(){backToStart()}
function chooseGrade(i){
 g=i;data.grade=i;chapters=courses(g);save()
 if(page=='home')home();else if(page=='intro')intro();else if(page=='lesson'){if(data.rec[g]){r=data.rec[g];goStep(r.step)}else begin()}else if(page==='contents')contents();else {topic=0;ex=0;mapPage(0)}
}
function taskView(i){ex=i;if(topic==0&&ex==0){if(data.rec[g]){r=data.rec[g];goStep(r.step)}else begin()}else lightLab()}
function adjust(){
 let a=$('speed');if(!a||playing)return
 $('fb').innerHTML='';$('clockText').textContent='Время от старта красного';$('time').textContent='0 с'
 if(a.checkValidity()){r.speed=a.valueAsNumber;sim=trainArt($('sim'),{...preset(),blueV:r.speed});save()}
}
function handle(e){
 const el=e.target.closest('[data-go]');if(!el||el.disabled)return
 const [cmd,i]=el.dataset.go.split(':'),n=Number(i)
 switch(cmd){
 case'tocBig':dlg.innerHTML='<h2>Содержание</h2><p>'+ages[g]+' классы</p><div class="tocBig">'+chapters.map((x,i)=>'<div><b>'+codeOf(i)+' '+x[1]+'</b><small>'+x[0]+'</small></div>').join('')+'</div>'+btn('К обложке','close','hot');dlg.showModal();break
 case'home':
   if (demoMode) location.replace(location.pathname)
   else home()
   break
 case'demoApple':
   location.assign('?demo=' + g)
   break
 case'grade':chooseGrade(n);break
 case'intro':intro();break
 case'voice':voice(n,true);break
 case'help':case'settings':dialogPage(cmd);break
 case'close':dlg.close();sound.pause();break
 case'start':topic=0;mapPage();break
 case'map':mapPage(-1);break
 case'resume':topic=0;if(data.rec[g])taskView(0);else mapPage();break
 case'contents':contents();break
 case'city':case'c':topic=n;mapPage(cmd=='city'?0:1);if(innerWidth<=880)$('right').scrollIntoView();break
 case'prev':case'next':topic=(topic+(cmd=='next'?1:7))%8;mapPage(cmd=='next'?1:-1);if(innerWidth<=880)$('right').scrollIntoView();break
 case'task':taskView(n);break

 case'extra3':followUp();break
 case'guide3':hint3();break
 case'choice':verify3(n);break
 case'repeat3':lightLab();break
 case'reason':
 if(n){passed3(review[topic][ex][3])}else{el.classList.add('miss');$('proof').innerHTML=note(review[topic][ex][3])}
 break
 case'advance':if(ex===4)mapPage();else taskView(ex+1);break
 case'pick':pick(n,el);break
 case'forward':goStep(stage+1);break
 case'back':goStep(stage-1,-1);break
 case'plus':case'minus':if(cmd=='plus')$('speed').stepUp();else $('speed').stepDown();adjust();break
 }
}
document.addEventListener('click',handle)
document.addEventListener('keydown',e=>{
 if(Workshop.isOpen())return
 if(e.target.matches('.spot,.cover.zoom')&&['Enter',' '].includes(e.key)){e.preventDefault();handle(e)}
 if(e.key==='Escape'&&!dlg.open&&page!='home'){if(page=='map'||page=='intro')home();else mapPage(-1)}
 if(page=='lesson'&&stage==2&&!dlg.open&&!playing&&e.target===document.body){
 if(e.key==='Enter')$('startTrial').click()
 if(e.key==='ArrowUp'||e.key==='ArrowDown'){e.preventDefault();if(e.key==='ArrowUp')$('speed').stepUp();else $('speed').stepDown();adjust()}
 }
})
document.addEventListener('change',e=>{let el=e.target;if(el.id=='grade')chooseGrade(+el.value);if(el.id=='vol'){data.audio=el.checked;if(!data.audio)sound.pause()}if(el.id=='slow')data.slow=el.checked;if(el.id=='rate'){data.rate=+el.value;sound.playbackRate=data.rate}save()})
document.addEventListener('input',e=>{if(e.target.id=='speed')adjust();else if(e.target.id=='value')$('fb').innerHTML=''})
document.addEventListener('focusin',e=>{if(['speed','value'].includes(e.target.id))e.target.select()})
document.addEventListener('submit',e=>{e.preventDefault();const cmd=e.target.dataset.submit;if(cmd=='solo')soloCheck();if(cmd=='number')number();if(cmd=='check')verify3();if(cmd=='run')run()})
