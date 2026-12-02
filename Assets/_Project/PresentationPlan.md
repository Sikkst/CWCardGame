# Графічне та звукове оформлення CardGamePrototype

## Напрям

Побажання автора: **виразний мальований стиль**. Зберігаємо тривожний
окультизм, відьомство, горор і темне фентезі. Силуети мають читатися на
невеликій карті: великі світлотіньові плями, видимі мазки, теплі свічки,
холодні тіні, багряні акценти. Інтерфейс — темне тло, світлий текст,
стримана рамка старого золота. Колір рідкості та текстова назва рідкості
залишаються видимими незалежно від ілюстрації.

## Послідовність

1. **Основа оформлення та меню.** Мальований фон, палітра, кнопки,
   наведення й фокус із клавіатури, м’яка поява, звуки UI, атмосферний фон,
   регулятори гучності. Перевірити вибір колоди та повернення з балансування.
2. **Карти та істоти.** Спочатку один завершений зразок для фізичної дії,
   заклинання, прикликання й ворожої істоти. Узгодити розмір ілюстрації,
   читабельність вартості, опису, атаки та здоров’я. Потім оформлювати
   наявний каталог невеликими наборами зі спільними мотивами трьох колод.
   Ілюстрація не повинна бути єдиним носієм ігрової інформації.
3. **Бойова анімація.** Підняття вибраної карти, виділення допустимих цілей,
   розіграш і скид, короткий рух атаки, спалах влучання, числа шкоди й
   лікування, прикликання та загибель. Анімація відображає результат моделі;
   подвійні натискання й анімації не повинні повторно виконувати команду.
4. **Інші екрани.** Поле бою, маршрут десяти кімнат, рамки нагород,
   ілюстрації подій і магазин. Зберегти доступ до описів, журналів і причин
   недоступності дії. Для модуля балансування першочергова читабельність
   полів і звіту, оформлення стриманіше за ігрові екрани.
5. **Завершений звук.** Різні сигнали фізичної дії, магії, прикликання,
   шкоди, лікування, золота й нагороди; короткі акценти перемоги та поразки.
   Окремі атмосферні теми меню, звичайного бою й боса. Перевірити накладання
   ефектів, гучність, переходи та відсутність клацання на стику петель.
6. **Перевірка збірки.** 1920×1080 і 1280×720, додатково 4:3;
   відсутність обрізаного тексту, керування мишею та клавіатурою,
   збереження гучності, повторне відкриття меню, завершення забігу.
   Після оформлення — повторна перевірка робочого ігрового циклу.

## Що вже інтегровано в першому наборі

- `Resources/Presentation/MenuBackdrop.png`: мальована ілюстрація головного меню.
- `OccultTheme`: спільна палітра і рамки; застосовано до меню й вибору колоди.
- `MenuButtonFeedback`, `MenuEntrance`: короткі косметичні анімації без Update.
- `MenuBackdrop`: заповнення екрана зі збереженням пропорцій.
- `MenuAtmosphere`: локальні AudioSource, атмосфера та UI-ефекти.
- `VolumePreferenceCommit`: збереження незалежної гучності атмосфери й ефектів.
- `MenuDrone.wav`: тиха 24-секундна атмосферна петля, **не завершений саундтрек**.
- `UiHover.wav`, `UiClick.wav`: оригінальні синтезовані UI-звуки.

Файли WAV відтворювано створюються скриптом `Audio/Source/GenerateMenuAudio.py`.
Сторонні записи, бібліотеки семплів і нові Unity-пакети не використано.
Параметри гучності зараз стосуються меню; бойовий звук підключатиметься
на відповідному етапі. Перемикання колод не перериває фонову петлю;
вихід у сцену балансування зупиняє аудіо прихованого меню.

## Джерело та промпт зображення

Створено вбудованим інструментом image_gen. У гру включено тільки другий,
мальований варіант. Початковий більш реалістичний ескіз не використовується.

Фінальний промпт:

> Transform this image into a much more expressive HAND-PAINTED 2D GAME
> ILLUSTRATION, not a photograph or realistic render. Preserve the wide 16:9
> composition and the quiet dark left third for live UI, the witch and raven
> on the right, the grimoire, candles, altar, underground chapel. Strongly
> stylized dark fantasy storybook illustration: bold angular silhouettes,
> confident visible brush strokes, carved ink contours, selective rough
> gouache texture, exaggerated long candle shapes, flowing witch hair,
> graphic readable shapes instead of tiny realistic detail. More saturated
> restrained plum and deep desaturated teal shadows, warm orange candlelight,
> copper-gold highlights and parchment. Unsettling occult horror, mature dark
> fantasy, no cute cartoon. Make the right half visually striking with a
> powerful witch silhouette, a raven, an open ritual book and luminous painted
> candles. Left third stays very dark, simple, unobstructed for buttons. No
> text, no lettering, no UI, no logos, no watermarks. Finished game background
> illustration at high resolution.

## Перевірка в Unity

Відкрити `Assets/Scenes/MainMenu.unity` та натиснути Play. Ручного
призначення посилань в Inspector не потрібно: меню знаходить нові ресурси
через Resources. Перевірити наведення, натискання, навігацію Tab/стрілками,
два регулятори гучності, усі три колоди та підтвердження вибору.
Відкрити балансування, повернутися до меню; почати забіг із вибраною колодою.
Після перезапуску перевірити збереження рівнів гучності.

Команда `Card Game > Validate Menu Presentation` перевіряє імпорт, посилання,
перемикання колод і створює зображення меню в `Logs/Presentation`.
Це Editor-перевірка; вона не підмінює прослуховування та перевірку анімацій
у Play Mode або Windows-збірці.

Виконано перевірку імпорту та переходів вибору колоди в Unity 6000.5.3f1.
Отримано й оглянуто зображення меню у 1920×1080, 1280×720, 1024×768.
Окремий batch-тест `MenuPresentationPlayCheck.Run` фактично входить у Play Mode
та перевіряє завершення появи меню, зміну масштабу при наведенні, стан
відтворення атмосфери, регулятори, вибір колоди, відкриття й закриття
балансування, призупинення й відновлення аудіо та старт забігу в підземеллі.
Тест відновлює попередні параметри гучності. Протоколи:
`Logs/Presentation/menu-validation.txt` і `Logs/Presentation/menu-playmode.txt`.
Ця перевірка стану AudioSource не є прослуховуванням звучання.

## Файли першого набору

Змінено наявні `Assets/Scripts/UI/MainMenuSceneController.cs` та
`Assets/Scripts/UI/RuntimeUIFactory.cs` (також виправлено подвійне затемнення
кольору кнопок). Створено під `Assets/_Project/`:

- `Scripts/UI/OccultTheme.cs`
- `Scripts/UI/MenuAtmosphere.cs`
- `Scripts/UI/MenuButtonFeedback.cs`
- `Scripts/UI/MenuEntrance.cs`
- `Scripts/UI/MenuBackdrop.cs`
- `Scripts/UI/VolumePreferenceCommit.cs`
- `Scripts/UI/Editor/MenuPresentationValidation.cs`
- `Scripts/UI/Editor/MenuPresentationPlayCheck.cs`
- `Resources/Presentation/MenuBackdrop.png`
- `Resources/Presentation/MenuDrone.wav`
- `Resources/Presentation/UiHover.wav`
- `Resources/Presentation/UiClick.wav`
- `Audio/Source/GenerateMenuAudio.py`
- `PresentationPlan.md`

Unity створює відповідні нові `.meta` файли та метадані нових папок.
Наявні сцени, ігрові assets та правила бою не змінено. Файли не видалялися.

## Участь автора

Графіку, прості ефекти, інтеграцію й базові анімації можна виконувати самостійно.
На кожному невеликому наборі потрібна оцінка художнього напряму й читабельності.
Прослуховування на реальних навушниках або колонках потрібне для оцінки
атмосфери й комфортної гучності. Повноцінні композиції або озвучення персонажів
можна обрати окремо, якщо синтезованого атмосферного супроводу буде недостатньо.
