// A follow-up can change the unknown and the givens. Each route supplies its own debrief.
// First key is the book chapter (0–23), second key is the exercise within it (0–4).
const Practice = (() => {
  const routes = new Map()
  function route(chapters, exercise, subject, stage, title, unit, explanation) {
    for (const chapter of chapters) {
      routes.set(chapter + ':' + exercise, {subject, stage, title, unit, explanation})
    }
  }
  route([8], 1, 0, 1, 'Остановись перед котом', 'м/с²',
    'При скорости 8 м/с такое торможение займёт 2 с. Средняя скорость 4 м/с даёт ровно 8 м пути.')
  route([0,8,16], 2, 0, 2, 'Поймай апорт', 'м',
    'В этом опыте корзина едет 3 м за секунду. За ту же секунду свободно падающее яблоко пролетает 5 м при g = 10 м/с².')
  route([8,16], 4, 0, 4, 'Догони автобус с места', 'м/с²',
    'Здесь велосипедист начинает с нулевой скорости. За 4 с он проезжает 24 м. Автобус за это время проходит 16 м и использует 8 м форы.')
  route([9,17], 0, 1, 0, 'Выбери тягу', 'Н',
    'После вычитания силы тяжести остаётся 4 Н. При массе 2 кг ускорение составит 2 м/с². За 3 с из покоя модель поднимется на 9 м.')
  route([1,9,17], 3, 1, 2, 'Перетяни канат', 'Н',
    'Твоя команда тянет на 50 Н сильнее. При массе 50 кг флажок ускоряется на 1 м/с² и за 2 с проходит 2 м.')
  route([9,17], 2, 1, 3, 'Раскрой парашют', 'Н',
    'На груз действуют 100 Н вниз и 60 Н вверх. Равнодействующая 40 Н даёт ускорение 4 м/с². Из покоя за 2 с груз проходит 8 м.')
  route([2], 0, 2, 0, 'Попади в центр на льду', 'м/с',
    'Каждую секунду камень теряет 1 м/с скорости. До остановки проходят 4 с, средняя скорость 2 м/с. Путь равен 8 м.')
  route([2], 4, 2, 2, 'Выбери высоту горки', 'м',
    'На гладком спуске санки разгоняются. На снегу эта энергия расходуется на преодоление трения. При коэффициенте 0,2 каждый метр высоты даёт 5 м пути.')
  route([11], 0, 3, 0, 'Подними ведро', 'Н',
    'При подъёме с ускорением к 60 Н силы тяжести добавляются 6 Н. Именно эта разница разгоняет ведро.')
  route([11], 1, 4, 0, 'Дотянись до колокола', 'м/с',
    'В верхней точке скорость шайбы равна нулю. Без потерь начальная энергия движения переходит в энергию подъёма на 5 м.')
  route([18], 0, 5, 0, 'Передай импульс', 'м/с',
    'При прямом упругом столкновении одинаковых шаров второй перенимает скорость первого. За 2 с он проходит 6 м.')
  route([18], 2, 5, 2, 'Прыжок из лодки', 'м/с',
    'Лодка вдвое тяжелее человека. Когда человек прыгает со скоростью 2 м/с относительно берега, лодка отходит в обратную сторону со скоростью 1 м/с.')
  route([18], 4, 5, 4, 'Загрузи вагонетку', 'кг',
    'Горизонтальный импульс остаётся равным 600 кг·м/с. При общей массе 150 кг скорость снижается до 4 м/с.')
  route([4], 0, 6, 0, 'Уравновесь качели', 'м',
    'Сравни произведения массы на плечо. Слева 40 × 1,5, справа 30 × 2. Они равны, поэтому качели в равновесии.')
  route([4], 4, 6, 3, 'Взвесь арбуз', 'м',
    'Гирька в шесть раз легче арбуза. Поэтому ей нужно плечо в шесть раз длиннее — 60 см.')
  route([3,10], 3, 7, 0, 'Проведи лодку через арку', 'кг',
    'Восемь литров воды весят столько же, сколько лодка массой 5 кг с 3 кг балласта. Выталкивающая сила уравновешивает тяжесть.')
  route([3], 4, 7, 3, 'Собери плот', 'бревна',
    'Одно бревно выдерживает 20 кг полезного груза. Четыре бревна дают необходимые 80 кг в этой модели.')

  function current() {
    return routes.get((8 * g + topic) + ':' + ex)
  }

  function key() {
    return 'practice_' + topic + '_' + ex
  }

  function badge(index) {
    return data.campaign?.[g]?.['practice_' + topic + '_' + index] ? '3D ✓' : '›'
  }

  function savedReview() {
    const record = data.campaign?.[g]?.[key()]
    if (!record || !current()) return ''
    return '<details class="theory"><summary>Мой заезд в 3D</summary>' + result(record) + '</details>'
  }

  function result(record) {
    const link = current()
    if (!record || !link) return ''
    return '<div class="note"><b>3D · ' + link.title + ' · ' + num(record.value) + ' ' + link.unit +
      '</b><br>' + link.explanation + '<br><small>Попыток до двери — ' + record.tries + '</small></div>'
  }

  function invitation() {
    const link = current()
    if (!link) return ''
    const old = data.campaign?.[g]?.[key()]
    const status = old ? 'Повторить' : 'Новые условия'
    return '<div id="practiceResult">' + result(old) + '</div>' +
      Workshop.launcher('practice', link.title, '<span>' + status + ' · 3D</span>')
  }

  function report(record) {
    const box = document.getElementById('practiceResult')
    if (!box || !record) return
    box.innerHTML = result(record)
    const label = document.querySelector('[data-play="practice"] span:last-child')
    if (label) label.textContent = 'Повторить · 3D'
    box.scrollIntoView({block:'nearest'})
  }

  return {current, key, invitation, report, badge, savedReview}
})()
