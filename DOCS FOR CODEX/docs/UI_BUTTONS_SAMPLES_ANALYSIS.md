# Анализ образцов кнопок: `I:\UI BUTTONS SAMPLES`

Документ фиксирует разбор файлов из папки с референсами UI-кнопок: таксономия стилей, дубликаты, покомпонентные отсылки к путям и рекомендации по применению.

## Объём и ограничения

- **Всего файлов в папке:** 32 (по списку каталога).
- **Просмотрено визуально:** 32 файла (31 PNG/JPG напрямую + `5ae17678fe917760f1dd7bbc_UI-Kit-WashMe.webp` после конвертации в PNG для анализа; исходник остаётся WebP на диске `I:\`).
- **Исходный WebP:** `I:\UI BUTTONS SAMPLES\5ae17678fe917760f1dd7bbc_UI-Kit-WashMe.webp` — см. раздел **I** ниже.

---

## Таксономия стилей (для выбора направления)

Ниже — группы, в которые естественно укладываются файлы из папки. Одна картинка может относиться к нескольким тегам.

| Направление | Суть | Когда уместно |
|-------------|------|----------------|
| **Design system / состояния** | Primary/Secondary/Tertiary/Danger, default/hover/active/disabled/loading/outline | Продуктовые админки, консистентность, доступность |
| **Flat / semi-flat** | Минимум объёма, лёгкие границы или тени | Универсально, быстрая реализация в WPF/CSS |
| **Тёмная тема + акценты** | Тёмный фон, яркие кнопки, контраст | Дашборды, «ночной» режим, ТВ/шоу-интерфейсы |
| **Neumorphism / мягкий объём** | Вдавленные/приподнятые формы, многослойные тени | Презентационные макеты; осторожно с контрастом |
| **Glassmorphism** | Полупрозрачность, blur, блики | Карточки поверх фото/видео |
| **Glossy / Web 2.0** | Сильный глянец, блик сверху | Ретро-эстетика, не для минималистичных систем |
| **Skeuomorphic / «физическая» кнопка** | Скос, толстая нижняя грань, металл | Игры, обложки, не системные формы |
| **Неон / glow** | Свечение, цветные обводки | Футуристика, хайлайты на тёмном |
| **Figma / спеки** | Auto Layout, тени в px, градиенты | Перенос в XAML/CSS по числам |

---

## Дубликаты и пары «одно и то же / очень близко»

- `I:\UI BUTTONS SAMPLES\Buttons.jpg` и `I:\UI BUTTONS SAMPLES\1740986721-image.png` — одна и та же сетка **PRIMARY / SECONDARY / TERTIARY / DANGER** с solid/outline и loading; в документации достаточно одного эталона.
- `I:\UI BUTTONS SAMPLES\maxresdefault.jpg` и `I:\UI BUTTONS SAMPLES\maxresdefault.png` — обложка урока «Урок №8 Делаем кнопки» с матрицей цветов × состояний; смысл совпадает, отличие — формат/сжатие.
- `I:\UI BUTTONS SAMPLES\d3cec65c1082edb02f33166f0edda62c.png` и `I:\UI BUTTONS SAMPLES\original-933bda60ffa987c385515cd8f6caaadc.png` — оба листа **«Figma Components - Button»** (адаптивная кнопка, сетка цветов и теней); дубликат смысла.
- `I:\UI BUTTONS SAMPLES\e2a0ee66765341.5b214c6db0253.png` по смыслу близок к `I:\UI BUTTONS SAMPLES\i.png` (тёмный фон, pill/rounded/outline/иконки) — пересечение паттернов, но разная компоновка.

---

## Покомпонентный разбор файлов (кратко, с отсылкой к пути)

### A. Системные сетки состояний (лучший референс для «библиотеки кнопок»)

- `I:\UI BUTTONS SAMPLES\Buttons.jpg` / `I:\UI BUTTONS SAMPLES\1740986721-image.png` — 4 роли × solid/active/disabled/loading + outline; скругление ~4–6px; палитра bootstrap-подобная.
- `I:\UI BUTTONS SAMPLES\maxresdefault.jpg` / `I:\UI BUTTONS SAMPLES\maxresdefault.png` — 6 цветовых колонок × 5 рядов (default/hover/pressed/disabled/loading); лёгкий градиент на default; **хорошая таблица для маппинга состояний в коде**.
- `I:\UI BUTTONS SAMPLES\839c8f28dfdfcac36c78d46c1702350e.png` — только **pill**: Primary (бирюзово-мятный) и Secondary (светлый), строки Hover / Disabled / Active / Loading со спиннером; акцент на **микровзаимодействие** (тень на hover).
- `I:\UI BUTTONS SAMPLES\original-118d013d5eb0fac6aadc40c3d49b39c9.png` — сетка **default / hover / active / disabled / focus** для default/primary/secondary/**pill**/**pill+icon**/**icon-only**; **focus ring** явно показан (важно для a11y).
- `I:\UI BUTTONS SAMPLES\original-e9dc4513e9dc683e6dd6db22fdcc7bf5.png` — логика **тени: усиление на hover, снятие на click, пастельный disabled**; две высоты кнопки в каждой теме (серый, синий, зелёный, красный).

### B. Крупные UI-kit листы (кнопки + формы + навигация)

- `I:\UI BUTTONS SAMPLES\1eebee919e1a3e9099d7610b41d3d1ef.jpg` — flat: solid vs outlined для neutral/primary/success/danger; рядом инпуты и переключатели (**единый радиус**).
- `I:\UI BUTTONS SAMPLES\flatstroke_1-o.png` — зелёно-коралловая палитра, **inset** для pressed, прогресс, теги; хорош как **dashboard-kit**.
- `I:\UI BUTTONS SAMPLES\ui_flatwebkit-o-o.png` — **тёмный фон**, много компонентов; блок Normal/Hover/Active для серой и красной кнопки; алерты, степпер, слайдеры — **референс тёмной темы целиком**.
- `I:\UI BUTTONS SAMPLES\576ed288565237.5dda75efe0f5d.png` — тёмный UI: кнопки, инпуты с success/error, модалка с CTA, алерты — **современный продуктовый набор**.
- `I:\UI BUTTONS SAMPLES\4eecd481866a370ffb494739c2d99123.jpg` — тёмно-синий фон, **5 акцентов** (красный, оранжевый, зелёный, синий, фиолетовый), прямоугольные и **pill**, табы; плюс мобильные хедеры — **мобильный kit**.
- `I:\UI BUTTONS SAMPLES\05269d71066719.5bb8723e99625.png` — широкий набор: градиенты, иконки, pill, dashed, текстовые ссылки — **исследование вариантов**, не минимальный DS.

### C. Тёмные / градиентные / «премиум» эффекты

- `I:\UI BUTTONS SAMPLES\gradient-ui-ux-design_52683-162934.png` — **neumorphism + glassmorphism**, тёмный шумный фон, круглые FAB, градиентные полосы Register/New User, pill Login/Logout — **сильный визуальный стиль**, тяжёлый для поддержки.
- `I:\UI BUTTONS SAMPLES\e783be4bb0c330c1e9f541e29efef336.jpg` — 18 вариантов на чёрном: полосы, неон, двойные обводки, металлик — **экспериментальные стили**, не база для форм.
- `I:\UI BUTTONS SAMPLES\https___dev-to-uploads.s3.amazonaws.com_uploads_articles_vjxe27twanfe1rro3o2l.png` — сетка 6×5 с подписями вроде Hover/Glow — **каталог CSS-эффектов** (градиенты, glow, outline).
- `I:\UI BUTTONS SAMPLES\7fd18b15b68d74da32fe013884c29edd.jpg` — два ряда «плоских» и два ряда с **толстой нижней гранью** (псевдо-3D); эталон **«chunky button»**.

### D. Глянец, скевоморфизм, металл

- `I:\UI BUTTONS SAMPLES\6cba435a4881287e9cb244a176e0e2c0.png` — **24 glossy** кнопки, 4 оттенка синего, круги/капсулы/металлическая рамка — **Web 2.0**; для бренда «2000-е» или иконки-стиль.
- `I:\UI BUTTONS SAMPLES\6d806489e83455c860f125fe1c069e77.jpg` — 4×4 **круглые** кнопки с **вдавленными** иконками; яркая радуга цветов — **декоративные иконки**, слабее по контрасту иконки/фона.
- `I:\UI BUTTONS SAMPLES\2a3c45ffe4a8a810a4b410a63e3956e6.png` — тёмный **toolbar** с глянцем и выпадашкой — **десктопный skeuomorphic bar**.

### E. Минимализм, контраст primary/secondary

- `I:\UI BUTTONS SAMPLES\c02c0df8f17f26c3b881bb823316d3b3.jpg` — три primary (синий, лосось, сланец) и три secondary (outline, светлый solid, тёмный outline) — **простая иерархия CTA**.
- `I:\UI BUTTONS SAMPLES\ac432772642071.5c05a226eff4c.png` — заголовок «BUTTONS»: **острые углы vs pill** × outline/solid × белый/бирюзовый/золото/красный на тёмно-синем — **чёткая матрица геометрии**.
- `I:\UI BUTTONS SAMPLES\i.png` — 8 цветов × **sharp / outline / pill / pill outline** + иконки круг/скруглённый квадрат/квадрат; подписи BLUE/GREEN и PRESSED — **шпаргалка по форм-факторам**.

### F. Figma-спеки и модальные сценарии

- `I:\UI BUTTONS SAMPLES\d3cec65c1082edb02f33166f0edda62c.png` / `I:\UI BUTTONS SAMPLES\original-933bda60ffa987c385515cd8f6caaadc.png` — Figma: padding, Light/Dark, сетка **цветной glow-тени** + колонка **flat pill** grey.
- `I:\UI BUTTONS SAMPLES\original-04d6625b41f8d0a5224044efada15c5e.png` — варианты **Delete** с панелями: градиент `#E36323`→`#DF5A18`, **inner highlight + цветная тень + обводка**; **corner smoothing 60%** (сквиркл) — готовые **числа для переноса**.
- `I:\UI BUTTONS SAMPLES\original-8433b91d8fe71e54ab4cea4e8be45ec3.png` — «Fancy Buttons» pill с **+**, бейджи solid/tint/outline — **компонентный лист**.
- `I:\UI BUTTONS SAMPLES\original-162b7ea1d24c743a576e96d612c4aec1.png` — модалки Success/Error с **pill CTA** и цветной тенью под кнопкой — **сценарий подтверждения**, не изолированная кнопка.

### G. Продуктовые скриншоты (контекст использования кнопок)

- `I:\UI BUTTONS SAMPLES\6cea0db288021a913bc2a0cf358e692a.jpg` — дашборд Taskori: **белая pill** для активного пункта меню, **серые/белые** мелкие CTA — **навигация и карточки**.
- `I:\UI BUTTONS SAMPLES\still-d9f9d2a3f435aa3f62c377d38e824d9b.png` — **нижний таб-бар** (иконки + подпись, активный цвет + точка) — это **не классическая кнопка**, а паттерн навигации; полезно если нужен **bottom nav**.

### H. Файлы с общим характером «иконки + тёмный фон»

- `I:\UI BUTTONS SAMPLES\e2a0ee66765341.5b214c6db0253.png` — «Buttons & Icons»: pill/rounded, outline, gradient, полупрозрачный, ряд ярких solid + круглые иконки.

### I. WashMe UI Kit (WebP)

**Файл:** `I:\UI BUTTONS SAMPLES\5ae17678fe917760f1dd7bbc_UI-Kit-WashMe.webp`

Полноэкранный **User Interface Asset Kit** для бренда **WASHME** на тёмном угольно-синем фоне: логотип кистью, подзаголовок «User Interface Asset Kit», внизу кредит «Prepared By Ryan Hayward Graphic Design».

**Кнопки и интерактив (релевантно к задаче):**

| Элемент | Стиль | Примечание |
|---------|--------|------------|
| CTA 1 | Pill, белый fill, текст бирюзовый | Высокий контраст на тёмном фоне |
| CTA 2 | Pill, ghost: тёмный фон, тонкая белая обводка, белый текст | Вторичное действие |
| CTA 3 | Pill, горизонтальный градиент синий → бирюза, белый текст | Акцентный призыв |
| Save | Крупный прямоугольник, сплошной средний синий, белый текст | Почти прямые углы или минимальный радиус |
| Dropdown | Белое поле, серый плейсхолдер, стрелка вниз | Форма, не «кнопка-зрачок» |
| View More | Белая полоса: синий квадрат-иконка слева, текст по центру, chevron справа | Составной контрол |
| Навбар | Белая полоса, иконки Home / профиль (активный — синий круг) / настройки | Паттерн табов |

**Типографика:** заявлен шрифт **Avenir**; показаны Heading 1–3, paragraph (бирюзовый), алфавит и цифры.

**Палитра:** сетка круглых свотчей — глубокий синий, бирюза, зелёный, фиолетовый, оранжевый, голубой, розово-красный + нейтрали (уголь, тёмно-синий, белый, серые).

**Иконки:** линейные белые пиктограммы (авто, карта, облако, часы, телефон, документ, колокольчик, дом, настройки и т.д.), плюс Facebook / Google+.

**Прочие контролы:** пагинация-точки, два toggle (зелёный on / розовый off), прогресс 20% и 100%, крестик закрытия, стрелка «назад», текстовая ссылка Cancel.

**Таксономия:** **тёмная тема + акценты**, **flat / semi-flat** CTA, сильный брендовый акцент (градиенты teal/blue). Подходит как референс **cohesive marketing-style kit** с чётким разделением primary (градиент / белый pill) и secondary (ghost pill).

---

## Рекомендации по «подходящим» стилям (обобщение)

1. **База для консистентного приложения (включая WPF):** опираться на сетки из раздела **A** — в первую очередь `I:\UI BUTTONS SAMPLES\Buttons.jpg`, `I:\UI BUTTONS SAMPLES\original-118d013d5eb0fac6aadc40c3d49b39c9.png` (с **focus**), `I:\UI BUTTONS SAMPLES\maxresdefault.png` или `I:\UI BUTTONS SAMPLES\839c8f28dfdfcac36c78d46c1702350e.png` для pill.
2. **Тёмная консоль / шоу-студия:** `I:\UI BUTTONS SAMPLES\ui_flatwebkit-o-o.png`, `I:\UI BUTTONS SAMPLES\576ed288565237.5dda75efe0f5d.png`, `I:\UI BUTTONS SAMPLES\e2a0ee66765341.5b214c6db0253.png`, `I:\UI BUTTONS SAMPLES\i.png` — согласованные **тёмный фон + яркие акценты**.
3. **Максимальный визуальный эффект (дороже в поддержке):** `I:\UI BUTTONS SAMPLES\gradient-ui-ux-design_52683-162934.png`, `I:\UI BUTTONS SAMPLES\e783be4bb0c330c1e9f541e29efef336.jpg`, `I:\UI BUTTONS SAMPLES\6cba435a4881287e9cb244a176e0e2c0.png`.
4. **Точные параметры из макета:** `I:\UI BUTTONS SAMPLES\original-04d6625b41f8d0a5224044efada15c5e.png`, пары **Figma Button** (`I:\UI BUTTONS SAMPLES\d3cec65c1082edb02f33166f0edda62c.png`).
5. **Брендированный светлый CTA на тёмном + градиентные pill:** `I:\UI BUTTONS SAMPLES\5ae17678fe917760f1dd7bbc_UI-Kit-WashMe.webp` (раздел **I**).

---

## Полный перечень файлов в папке (для навигации)

| Файл |
|------|
| `I:\UI BUTTONS SAMPLES\05269d71066719.5bb8723e99625.png` |
| `I:\UI BUTTONS SAMPLES\1740986721-image.png` |
| `I:\UI BUTTONS SAMPLES\1eebee919e1a3e9099d7610b41d3d1ef.jpg` |
| `I:\UI BUTTONS SAMPLES\2a3c45ffe4a8a810a4b410a63e3956e6.png` |
| `I:\UI BUTTONS SAMPLES\4eecd481866a370ffb494739c2d99123.jpg` |
| `I:\UI BUTTONS SAMPLES\576ed288565237.5dda75efe0f5d.png` |
| `I:\UI BUTTONS SAMPLES\5ae17678fe917760f1dd7bbc_UI-Kit-WashMe.webp` |
| `I:\UI BUTTONS SAMPLES\6cba435a4881287e9cb244a176e0e2c0.png` |
| `I:\UI BUTTONS SAMPLES\6cea0db288021a913bc2a0cf358e692a.jpg` |
| `I:\UI BUTTONS SAMPLES\6d806489e83455c860f125fe1c069e77.jpg` |
| `I:\UI BUTTONS SAMPLES\7fd18b15b68d74da32fe013884c29edd.jpg` |
| `I:\UI BUTTONS SAMPLES\839c8f28dfdfcac36c78d46c1702350e.png` |
| `I:\UI BUTTONS SAMPLES\ac432772642071.5c05a226eff4c.png` |
| `I:\UI BUTTONS SAMPLES\Buttons.jpg` |
| `I:\UI BUTTONS SAMPLES\c02c0df8f17f26c3b881bb823316d3b3.jpg` |
| `I:\UI BUTTONS SAMPLES\d3cec65c1082edb02f33166f0edda62c.png` |
| `I:\UI BUTTONS SAMPLES\e2a0ee66765341.5b214c6db0253.png` |
| `I:\UI BUTTONS SAMPLES\e783be4bb0c330c1e9f541e29efef336.jpg` |
| `I:\UI BUTTONS SAMPLES\flatstroke_1-o.png` |
| `I:\UI BUTTONS SAMPLES\gradient-ui-ux-design_52683-162934.png` |
| `I:\UI BUTTONS SAMPLES\https___dev-to-uploads.s3.amazonaws.com_uploads_articles_vjxe27twanfe1rro3o2l.png` |
| `I:\UI BUTTONS SAMPLES\i.png` |
| `I:\UI BUTTONS SAMPLES\maxresdefault.jpg` |
| `I:\UI BUTTONS SAMPLES\maxresdefault.png` |
| `I:\UI BUTTONS SAMPLES\original-04d6625b41f8d0a5224044efada15c5e.png` |
| `I:\UI BUTTONS SAMPLES\original-118d013d5eb0fac6aadc40c3d49b39c9.png` |
| `I:\UI BUTTONS SAMPLES\original-162b7ea1d24c743a576e96d612c4aec1.png` |
| `I:\UI BUTTONS SAMPLES\original-8433b91d8fe71e54ab4cea4e8be45ec3.png` |
| `I:\UI BUTTONS SAMPLES\original-933bda60ffa987c385515cd8f6caaadc.png` |
| `I:\UI BUTTONS SAMPLES\original-e9dc4513e9dc683e6dd6db22fdcc7bf5.png` |
| `I:\UI BUTTONS SAMPLES\still-d9f9d2a3f435aa3f62c377d38e824d9b.png` |
| `I:\UI BUTTONS SAMPLES\ui_flatwebkit-o-o.png` |
