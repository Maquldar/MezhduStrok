function trainArt(el, cfg) {
  const W=800, rail=367, ink='#142f5c', paper='#fff8e7', gold='#efb844', red='#c43b2b', blue='#2163a9';
  const id='tr'+(trainArt.serial=(trainArt.serial||0)+1);
  const rnd=()=>((seed=seed*16807%2147483647)/2147483647);
  let seed=621;
  const many=(n,f)=>Array.from({length:n},(_,i)=>f(i)).join('');
  const path=(d,fill,attrs='')=>`<path d="${d}" fill="${fill}" ${attrs}/>`;
  const stroke=(d,c,w=2,attrs='')=>path(d,'none',`stroke="${c}" stroke-width="${w}" ${attrs}`);
  const tree=(x,y,h,col)=>`<path fill="${col}" transform="translate(${x} ${y}) scale(${h/80})" d="M-2 0v-10h-18l11-18-7 1 10-17h-6l9-19-3 1L0-80 7-61l-4-2 9 19H7l9 16-7-1 11 19H2V0Z"/>`;
  const hill=(x,y,s)=>`<g transform="translate(${x} ${y}) scale(${s})">
    <path d="M-168 150 -96 84 -74 77 -56 50 -42 45 -24 22 -16 24 0 0 18 19 27 21 48 47 58 45 80 74 89 71 172 150Z" fill="#648eb3"/>
    <path d="M-24 22 -16 24 0 0 18 19 27 21 48 47 58 45 77 70 48 58 37 66 17 48 28 81 3 51 -2 27 -15 43 -13 33 -41 64 -35 51 -66 72 -42 45Z" fill="#fffcec"/>
    <path d="M0 0 -22 74 -44 106 -32 75 -75 104 -10 31 -16 24Z M26 32 38 62 57 75 49 64 78 93 66 71Z M-56 50 -65 74 -95 84 -73 74Z" fill="#b3d1dc"/>
    <path d="M-67 126 -28 87 -39 109 -12 76 0 38 15 95 8 86 25 121 60 129 53 109 79 136 97 125 92 96 138 148H-117Z" fill="#4979a4"/>
    ${stroke('M-94 102 -54 78M-91 112 -63 93M-26 75 -10 52M-17 73 -11 65M47 81 83 106M48 86 64 98M79 79 103 102','#bad6de',1.5)}
  </g>`;
  const pines=many(70,()=>{const x=Math.round(rnd()*800),y=225+Math.sin(x/106+4)*20;return tree(x,Math.round(y+15),Math.round(20+rnd()*41),'#31676e')});
  const wheel=(x,c)=>`<g transform="translate(${x} -24)">
    <circle r="24" fill="${ink}"/><circle r="20" fill="${c}" stroke="#fff2c5" stroke-width="3"/>
    <g data-spin>${many(4,i=>`<path d="M-17 0H17" transform="rotate(${i*45})" stroke="#f3b54c" stroke-width="3"/>`)}
      <circle cy="12" r="3.8" fill="${paper}" stroke="${ink}" stroke-width="1.5"/></g>
    <circle r="7" fill="${ink}"/><circle r="4.5" fill="${gold}"/>
  </g>`;
  const train=(c,sign,shade)=>`<g data-cart>
    <g transform="scale(${sign} 1)" stroke-linejoin="round">
      <g fill="#fffcf2" stroke="#7899a8" stroke-width="1.5">
        ${many(4,()=>'<path data-puff d="M-13 5C-27 6-27-8-16-8Q-12-22 2-14C14-15 16-4 9 0Q9 11-3 8Q-11 12-13 5Z"/>')}
      </g>
      <g stroke="${ink}" stroke-width="3.5">
        <path d="M-174-43V-130H-116V-43Z" fill="${c}"/>
        <path d="M-176-120H-116V-130H-176Z" fill="${shade}" stroke="none"/>
        <path d="M-184-130L-178-141H-114L-105-130Z" fill="${c}"/>
        <path d="M-169-84V-103Q-169-118-146-118T-123-103V-84Z" fill="#f5bc50"/>
        <path d="M-164-90V-103Q-164-113-146-113T-128-103V-90Z" fill="#c4e0ea" stroke-width="2"/>
        <path d="M-159-93L-142-109M-143-93L-134-101" fill="none" stroke="white"/>
        <path d="M-146-113V-89"/>
        <path d="M-111-85V-99Q-111-115-99-115T-87-99V-85Z" fill="${gold}"/>
        <path d="M-62-85V-112L-69-128H-34L-41-112V-85Z" fill="${shade}"/>
        <path d="M-68-121L-71-130H-32L-35-121Z" fill="${gold}"/>
        <path d="M-129-99H-36Q-17-99-17-72T-34-43H-129Z" fill="${c}"/>
        <path d="M-17-85Q-2-85-2-74T-17-63Z" fill="${gold}"/>
        <path d="M-128-53H-31V-45H-128" fill="${shade}" stroke="none"/>
        <path d="M-36-99Q-24-79-35-43" fill="none"/>
        <path d="M-173-49H-22L-2-8H-32L-47-32H-173Z" fill="${c}"/>
        <path d="M-181-50H-17V-42H-181Z" fill="${gold}"/>
        <path d="M-31-32L-20-12M-23-29L-14-12" stroke="#f4ba5d" stroke-width="2.5"/>
        <rect x="-165" y="-91" width="130" height="44" rx="7" fill="${paper}" stroke="${shade}"/>
      </g>
      ${[-151,-98,-45].map(x=>wheel(x,c)).join('')}
      <g data-rod><path d="M-151-24H-45" stroke="${ink}" stroke-width="8"/><path d="M-151-24H-45" stroke="#f5ca6b" stroke-width="4"/></g>
    </g>
    <text data-v x="${-100*sign}" y="-58" fill="${ink}" font-size="31" font-weight="bold"></text>
  </g>`;
  const s=390/(+cfg.redD + +cfg.blueD);
  const flag=205+cfg.redD*s;
  const mark=(col)=>`<g fill="${col}"><path data-gap stroke="${col}" stroke-width="3" fill="none"/><text data-metres y="463" font-weight="bold" font-size="34"></text></g>`;
  el.innerHTML=`<svg xmlns="http://www.w3.org/2000/svg" role="img" viewBox="0 0 800 484" style="display:block;width:100%;height:auto;overflow:hidden" text-anchor="middle" font-family="Georgia,serif" stroke-linejoin="round" stroke-linecap="round">
    <title>Алматы. Два поезда у флажка</title>
    <defs>
      <linearGradient id="${id}sky" y2="1" x2="0"><stop stop-color="#9ecddd"/><stop offset="1" stop-color="#fff3cf"/></linearGradient>
      <pattern id="${id}dots" width="5" height="5" patternUnits="userSpaceOnUse"><circle cx="2" cy="2" r="0.9" fill="${ink}" opacity=".1"/></pattern>
      <pattern id="${id}sleep" width="25" height="14" patternUnits="userSpaceOnUse"><path d="M1 0H19L16 12H-2Z" fill="#604336"/></pattern>
    </defs>
    <rect width="800" height="484" fill="${paper}"/>
    <rect width="800" height="227" fill="url(#${id}sky)"/>
    <circle cx="280" cy="95" r="60" fill="#ffcd65"/>
    <path fill="#fffbee" d="M-2 83H180Q176 69 151 72Q142 51 115 58Q90 16 55 52Q22 39 16 62L-2 63Z M359 56H504Q496 46 475 46Q466 30 451 36Q432 9 413 28Q394 25 390 44Q366 43 359 56 M646 83H826V43Q813 37 799 43Q758 15 731 53Q692 40 681 71Q653 68 646 83"/>
    ${hill(46,89,1.2)}${hill(382,60,1.25)}${hill(163,93,1.1)}${hill(795,82,1.26)}${hill(245,122,.9)}${hill(548,97,1)}
    <path d="M397 225Q457 177 553 178Q622 123 699 150T810 177V265H370Z" fill="#487c77"/>
    <g transform="translate(643 145)">
      ${stroke('M-12 0L-3-56V-83H3V-56L12 0M0-83V-125M-6-34L8-14M7-34L-8-14M-6-37H6',ink,3)}
      ${stroke('M0-90V-98M0-107V-113',red,4)}
      <rect x="-12" y="-66" width="24" height="9" fill="${gold}" stroke="${ink}" stroke-width="2"/>
      ${stroke('M-8-78H8M-11-72H11M-10-49H10M-11-45H11',ink,3)}
      <circle cy="-126" r="4.5" fill="${red}"/>
    </g>
    <path d="M637 122Q515 209 251 228" fill="none" stroke="${ink}" stroke-width="2.4"/>
    <g data-lift><path d="M0 0V11" stroke="${ink}" stroke-width="3"/><rect x="-17" y="11" width="34" height="23" rx="6" fill="${red}" stroke="${ink}" stroke-width="2.5"/><path d="M-12 16H-2V24H-12ZM2 16H12V24H2Z" fill="${paper}"/></g>
    ${pines}
    <path d="M-5 240Q110 190 235 206Q358 235 475 235Q602 245 710 188L805 200V355H-5Z" fill="#31676e"/>
    <path d="M-5 220Q127 235 227 255T488 243Q673 216 805 264V380H-5Z" fill="#d1dfc2"/>
    <path d="M-5 284Q130 260 290 269T805 276V371H-5Z" fill="#f9edd0"/>
    <rect width="800" height="368" fill="url(#${id}dots)"/>
    ${stroke('M0 367H800',ink,6)}
    <rect width="800" height="14" y="369" fill="url(#${id}sleep)"/>
    ${stroke('M0 384H800',ink,3)}
    <g transform="translate(${flag} 0)">
      ${stroke('M0 350V393M0 407V464',ink,2)}
      ${stroke('M0 368V206',ink,5)}
      <path data-flag fill="#ffd258" stroke="${ink}" stroke-width="3"/>
      <circle cy="202" r="7" fill="${gold}" stroke="${ink}" stroke-width="3"/>
    </g>
    ${train(red,1,'#852638')}${train(blue,-1,'#183c76')}
    ${mark(red)}${mark(blue)}
  </svg>`;
  const svg=el.firstElementChild;
  const all=(tag,host=svg)=>Array.from(host.querySelectorAll('[data-'+tag+']'));
  const carts=all('cart'), gaps=all('gap'), metres=all('metres'), speed=all('v');
  const wheels=carts.map(c=>all('spin',c)), rods=all('rod'), steam=carts.map(c=>all('puff',c));
  const lift=all('lift')[0], pennant=all('flag')[0];
  const fmt=n=> n>0 && n<.005 ? '<0,01' : String(Math.round(n*100)/100).replace('.',',');
  const trans=(g,x,y)=>g.setAttribute('transform','translate('+x+' '+y+')');
  function seek(t) {
    const d=[+cfg.redD,+cfg.blueD], v=[+cfg.redV,+cfg.blueV], wait=Math.max(0,+cfg.delay||0);
    const finish=d[1]===0?d[0]/v[0]:Math.min(d[0]/v[0],wait+d[1]/v[1]);
    t=Math.max(0,Math.min(finish,+t||0));
    const remaining=[];
    for(let i=0;i<2;i++){
      const sign=i?-1:1, active=Math.max(0,t-(i?wait:0)), travelled=Math.min(d[i],v[i]*active);
      const left=Math.max(0,d[i]-travelled)<1e-7?0:d[i]-travelled;
      const nose=flag-sign*left*s, edge=flag-sign*4, angle=travelled*s/24;
      trans(carts[i],nose-sign*3,rail);
      wheels[i].forEach(g=>g.setAttribute('transform','rotate('+(angle*180/Math.PI)+')'));
      trans(rods[i],-Math.sin(angle)*12,Math.cos(angle)*12);
      steam[i].forEach((p,k)=>{
        const phase=(active*(.27+v[i]*.043)+k*.25)%1;
        p.setAttribute('opacity',t<wait && i?0:Math.max(0,1-Math.pow(phase,2)).toFixed(2));
        p.setAttribute('transform',`translate(${-52-109*phase} ${-142-47*phase+3*Math.sin(phase*15)}) scale(${.38+phase*1.24})`);
      });
      speed[i].textContent=fmt(v[i])+' м/с';
      const amount=fmt(left)+' м', offset=Math.max(48+Math.max(0,amount.length-3)*8,left*s*.5);
      metres[i].textContent=amount;
      metres[i].setAttribute('x',flag-sign*offset);
      const head=(x,e)=>`M${x+e*9} 402L${x} 408l${e*9} 6`;
      gaps[i].setAttribute('d',left===0?
        `M${flag-sign*27-10} 410l7 7 14 -15` :
        `M${nose} 390V416M${edge} 395V416M${nose} 408H${edge}`+(left*s>29?head(nose,sign)+head(edge,-sign):''));
      remaining.push(amount);
    }
    const z=.32+.1*t;
    trans(lift,637*(1-z)**2+2*515*z*(1-z)+251*z*z,122*(1-z)**2+2*209*z*(1-z)+228*z*z);
    const drift=4*Math.sin(t*6);
    pennant.setAttribute('d',`M0 208Q16 ${211+drift} 34 ${207+drift}L67 ${217+drift}Q45 ${220+drift} 34 225T0 235Z`);
    svg.setAttribute('aria-label',`До флажка красному поезду осталось ${remaining[0]}, синему — ${remaining[1]}. Скорости ${fmt(v[0])} и ${fmt(v[1])} м/с.`);
  }
  seek(0);
  return {seek};
}
