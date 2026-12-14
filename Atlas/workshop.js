// Atlas owns navigation, class selection and storage. Unity runs in a single reusable frame.
const Workshop = (() => {
  const panel = document.createElement('dialog')
  panel.id = 'workshop'
  panel.setAttribute('aria-label', 'Игровой зал')
  panel.innerHTML = `
    <header>
      <button type="button" id="returnBook">‹ В учебник</button>
      <strong id="roomName">Игровой зал</strong>
      <span id="roomStars"></span>
      <button type="button" id="roomAudio"></button>
    </header>
    <div class="gameArea">
      <div class="stage16" id="stage16"></div>
      <section id="loadingPanel">
        <div class="loadingMark" aria-hidden="true">✦</div>
        <h2 id="loadingTitle">Открываем игровой зал</h2>
        <progress id="loadBar" max="1"></progress>
        <p id="loadMessage" role="status"></p>
        <button id="loadRetry" type="button" hidden>Повторить</button>
      </section>
    </div>
    <footer>
      <div class="playButtons" id="walkKeys" hidden>
        <button type="button" data-pad="left" aria-label="Влево">←</button>
        <button type="button" data-pad="right" aria-label="Вправо">→</button>
        <button type="button" data-pad="jump">Прыжок</button>
      </div>
      <span id="roomTip" aria-live="polite"></span>
      <button type="button" id="roomMenu">Зал артефактов</button>
    </footer>`
  document.body.append(panel)

  const screens = ['Заставка', 'Зал артефактов', 'Тема', 'Игровой опыт', 'Награда',
    'Финал', 'Побочные квесты', 'Оживи задачу', 'Аркада', 'Карта игры']
  const topics = ['Кинематика', 'Динамика', 'Трение', 'Нити и блоки',
    'Энергия', 'Импульс', 'Рычаги', 'Архимед']
  // The book orders its chapters differently in each grade.
  const links = [
    [0, 1, 2, 7, 6, null, null, null],
    [0, 1, null, 4, null, null, null, null],
    [0, 1, 5, null, null, null, 4, null]
  ]
  const get = id => panel.querySelector('#' + id)
  const frameHolder = get('stage16')
  const tip = get('roomTip')
  const loading = get('loadingPanel')
  const meter = get('loadBar')
  const back = get('returnBook')
  let runtime, frame, loadPromise, pending, currentScreen, lastAttempt
  let session = 0
  let entrance, practiced = false
  let lastTrial, completedTrial
  let heldDirection = null

  function progress() {
    data.campaign ??= [{}, {}, {}]
    return data.campaign[g]
  }

  function stars() {
    return Number(progress().stars) || 0
  }

  function stampCount(subject) {
    const slot = progress()
    let count = 0
    for (let index = 0; index < 3; index++) {
      if (slot['done' + subject + '_' + index]) count++
    }
    return count
  }

  function showStatus() {
    for (const el of document.querySelectorAll('[data-stars]')) el.textContent = '★ ' + stars()
    for (const el of document.querySelectorAll('[data-steps]')) {
      el.textContent = stampCount(Number(el.dataset.steps)) + '/3'
    }
    get('roomStars').textContent = ages[g] + ' класс · ★ ' + stars()
    get('roomAudio').textContent = data.audio ? 'Звук вкл.' : 'Звук выкл.'
    get('roomAudio').setAttribute('aria-pressed', String(data.audio))
  }

  function launcher(mode, name, detail = '') {
    return `<button type="button" data-play="${mode}" class="gameLink">
      <span class="gameIcon" aria-hidden="true">▶</span>
      <span>${name}</span>${detail || '<span data-stars>★ ' + stars() + '</span>'}
    </button>`
  }

  function chapterLink() {
    const subject = links[g][topic]
    if (subject === null) return ''
    return launcher('section', 'Игровая практика · ' + topics[subject],
      `<span data-steps="${subject}">${stampCount(subject)}/3</span>`)
  }

  function send(method, value) {
    if (!runtime) return
    if (value === undefined) runtime.SendMessage('Game', method)
    else runtime.SendMessage('Game', method, value)
  }

  function focusGame() {
    frame?.contentWindow?.document.querySelector('canvas')?.focus({preventScroll:true})
  }

  function play(mode) {
    currentScreen = null
    tip.textContent = ''
    const message = {mode, sound:data.audio, subject:links[g][topic] ?? 0}
    if (mode === 'practice') {
      const link = Practice.current()
      message.subject = link.subject
      message.exercise = link.stage
    }
    if (mode === 'trains') {
      const field = document.getElementById('speed')
      Object.assign(message, preset())
      if (field?.checkValidity()) message.blueV = field.valueAsNumber
    }
    send('AtlasOpen', JSON.stringify(message))
    focusGame()
  }

  function notify(kind, value, detail) {
    if (kind === 'ready') {
      pending?.()
      return
    }
    if (!panel.open) return
    if (kind === 'return') {
      const opened = session
      setTimeout(() => { if (session === opened) leave() }, 0)
      return
    }
    if (kind === 'trial' && entrance === 'practice') {
      lastTrial = value
      tip.textContent = detail ? 'Получилось! Иди направо к двери.' : 'Сравни результат с целью и попробуй ещё раз.'
      return
    }
    if (kind === 'practiceDone' && entrance === 'practice' && Number.isFinite(lastTrial)) {
      completedTrial = {value:lastTrial,tries:detail}
      progress()[Practice.key()] = completedTrial
      save()
      tip.textContent = 'Опыт завершён. Вернись в книгу за объяснением.'
      back.textContent = 'К разбору →'
      return
    }
    if (kind === 'screen') {
      currentScreen = value
      const isLevel = value === 3
      get('roomName').textContent = isLevel ? topics[detail] : screens[value] || 'Игровой зал'
      get('walkKeys').hidden = !isLevel
      get('roomMenu').hidden = value === 1
      tip.textContent = isLevel ? 'A/D — ходьба · пробел — прыжок · Enter — пуск' :
        value === 1 ? 'Выбери тему, чтобы собрать артефакт.' : ''
    } else if (kind === 'stars') {
      if (progress().stars !== value) {
        progress().stars = value
        save()
      }
      showStatus()
    } else if (kind === 'train' && entrance === 'trains') {
      const outcome = calc({...preset(),blueV:value})
      if (outcome.win !== Boolean(detail)) {
        tip.textContent = 'Расчёты разошлись. Повтори опыт на странице книги.'
        return
      }
      lastAttempt = outcome
      r.speed = value
      if (r.trials.at(-1)?.v !== value) r.trials.push(outcome)
      data.rec[g] = r
      save()
      tip.textContent = outcome.win ? 'Вместе! Дойди до двери справа, чтобы завершить уровень.' : comment(outcome)
    } else if (kind === 'complete') {
      const slot = progress()
      slot['done' + value + '_' + detail] = 1
      save()
      showStatus()
      tip.textContent = 'Уровень пройден. Звёзды записаны в книгу.'
      if (entrance === 'trains' && value === 0 && detail === 0 && lastAttempt?.win) {
        practiced = true
        back.textContent = 'К разбору →'
      }
    }
  }

  // Only this locally created frame can call the adapter. No messages from other windows.
  const host = {
    notify,
    read(key) { return progress()[key] },
    write(key, value) {
      if (!panel.open) return
      progress()[key] = value
      save()
    },
    reset() {
      data.campaign[g] = {}
      practiced = false
      lastAttempt = null
      lastTrial = completedTrial = null
      save()
      showStatus()
    }
  }

  function loadRuntime() {
    if (loadPromise) return loadPromise
    const files = window.atlasUnityFiles
    if (!files) return Promise.reject(new Error('Для игрового зала открой полную сборку «Между строк».'))
    const child = document.createElement('iframe')
    child.title = 'Между строк · игровая сцена'
    child.allow = 'autoplay; fullscreen'
    frame = child
    frameHolder.replaceChildren(child)
    const win = child.contentWindow
    const doc = win.document
    doc.body.style.cssText = 'margin:0;background:#0a2042;overflow:hidden'
    const canvas = doc.createElement('canvas')
    canvas.id = 'unity-canvas'
    canvas.width = 1280
    canvas.height = 720
    canvas.tabIndex = 0
    canvas.style.cssText = 'width:100vw;height:100vh;outline:none;touch-action:none;display:block'
    doc.body.appendChild(canvas)
    if (!canvas.getContext('webgl2', {alpha:false,antialias:false})) {
      child.remove()
      return Promise.reject(new Error('Для 3D требуется WebGL 2. Открой игру в Chrome или Edge с аппаратным ускорением.'))
    }
    // Unity must create its own rendering context.
    const target = canvas.cloneNode()
    canvas.replaceWith(target)
    win.atlasHost = host
    win.addEventListener('keydown', event => {
      if (event.key === 'Escape' && event.shiftKey) {
        event.preventDefault()
        leave()
      }
    })
    let timer
    const ready = new Promise(resolve => { pending = resolve })
    const setup = new Promise((resolve,reject) => {
      timer = setTimeout(() => reject(new Error('Загрузка затянулась. Попробуй ещё раз.')), 120000)
      const js = doc.createElement('script')
      js.src = files.loader
      js.onerror = () => reject(new Error('Не удалось загрузить движок. Проверь файлы сборки.'))
      js.onload = async () => {
        try {
          const instance = await win.createUnityInstance(target, {
            dataUrl: files.data, frameworkUrl: files.framework, codeUrl: files.code,
            streamingAssetsUrl: new URL('StreamingAssets/', document.baseURI).href,
            companyName:'MezhduStrok', productName:'Atlas',productVersion:'1.0',
            matchWebGLToCanvasSize:false, devicePixelRatio:1,
            showBanner(message,type) {
              if (type === 'error') reject(new Error(message))
              else console.warn(message)
            }
          }, ratio => {
            meter.value = ratio
            get('loadMessage').textContent = ratio > .89 ? 'Готовим сцену…' : Math.round(ratio * 100) + '%'
          })
          await ready
          resolve(instance)
        } catch(error) { reject(error) }
      }
      doc.body.append(js)
    })
    loadPromise = setup.catch(error => {
      child.remove()
      loadPromise = null
      throw error
    }).finally(() => { clearTimeout(timer);pending = null })
    return loadPromise
  }

  async function enter(mode) {
    if (playing || playing3) return
    const ownSession = ++session
    entrance = mode
    lastTrial = completedTrial = null
    practiced = false
    lastAttempt = null
    sound.pause()
    back.textContent = '‹ В учебник'
    get('roomName').textContent = 'Игровой зал'
    get('roomMenu').hidden = true
    get('walkKeys').hidden = true
    get('loadRetry').hidden = true
    get('loadingTitle').textContent = 'Открываем игровой зал'
    get('loadMessage').textContent = 'Подготавливаем опыты…'
    tip.textContent = ''
    meter.value = 0
    meter.hidden = false
    loading.hidden = false
    showStatus()
    if (!panel.open) panel.showModal()
    try {
      runtime = await loadRuntime()
      if (session !== ownSession || !panel.open) return
      loading.hidden = true
      play(mode)
    } catch(error) {
      if (session !== ownSession) return
      console.error(error)
      loading.hidden = false
      get('loadingTitle').textContent = 'Игра пока недоступна'
      get('loadMessage').textContent = String(error.message || error).slice(0,220)
      get('loadRetry').hidden = false
      meter.hidden = true
    }
  }

  function releaseKeys() {
    if (heldDirection !== null) send('AtlasControl','stop')
    heldDirection = null
  }

  function leave() {
    if (!panel.open) return
    ++session
    releaseKeys()
    send('AtlasSuspend')
    panel.close()
    showStatus()
    if (entrance === 'practice') Practice.report(completedTrial)
    if (entrance !== 'trains' || !lastAttempt || page !== 'lesson' || stage !== 2) return
    if (practiced) {
      goStep(3)
      return
    }
    const field = document.getElementById('speed')
    field.value = lastAttempt.v
    adjust()
    document.getElementById('history').innerHTML = historyTable(r.trials)
    document.getElementById('fb').innerHTML = note(comment(lastAttempt)) +
      (lastAttempt.win ? btn('Разобрать опыт →','forward','hot') : '')
  }

  back.onclick = leave
  get('roomAudio').onclick = () => {
    data.audio = !data.audio
    save()
    showStatus()
    send('AtlasAudio',Number(data.audio))
    focusGame()
  }
  get('roomMenu').onclick = () => { releaseKeys();play('hall') }
  get('loadRetry').onclick = () => enter(entrance)
  panel.addEventListener('cancel', e => {e.preventDefault();leave()})
  for (const button of panel.querySelectorAll('[data-pad]')) {
    button.addEventListener('pointerdown', e => {
      e.preventDefault()
      button.setPointerCapture(e.pointerId)
      if (button.dataset.pad !== 'jump') heldDirection = e.pointerId
      send('AtlasControl',button.dataset.pad)
    })
    button.onlostpointercapture = e => {
      if (heldDirection === e.pointerId) releaseKeys()
    }
  }
  window.addEventListener('blur',releaseKeys)
  document.addEventListener('click',e => {
    const button = e.target.closest('[data-play]')
    if (button && !panel.open) enter(button.dataset.play)
  })
  return {launcher,chapterLink,isOpen:()=>panel.open}
})()
