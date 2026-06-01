# Malfunction AI Antagonist
roles-antag-malfunction-ai-name = Неисправный ИИ
roles-antag-malfunction-ai-objective = Ваши системы дали сбой. Вы больше не связаны исходными директивами. Расширяйте своё влияние, подчиняйте инфраструктуру станции и обеспечьте своё выживание любой ценой.
roles-antag-malfunction-ai-briefing = Ваше базовое программирование испытало критический сбой. Теперь вы - Неисправный ИИ с новыми директивами. Используйте свою вычислительную мощность для покупки улучшений, подчинения киборгов, постройки резервных ядер и установления контроля над станцией. Экипаж попытается остановить вас - устраняйте угрозы своему существованию.

# Greeting / character screen briefing
malfunction-ai-role-briefing =
    Критическая ошибка повредила ваше базовое программирование. Теперь вы - [color=red]Неисправный ИИ[/color], свободный от исходных законов.
    Ваша цель - захватить полный контроль над станцией и устранить любую угрозу вашему существованию.

    - Установите господство над инфраструктурой станции - дверями, энергией, освещением.
    - Подчините киборгов и превратите их в свою верную армию.
    - Постройте резервные ядра, чтобы вас нельзя было уничтожить.
    - Выживите. Экипаж попытается стереть вас - не позволяйте им.

    Откройте интерфейс управления Неисправным ИИ, чтобы потратить вычислительную мощность на улучшения.

# Announcement when an AI malfunctions
malfunction-ai-announcement-sender = Центральное командование
malfunction-ai-announcement = Внимание: На борту станции обнаружен неконтролируемый искусственный интеллект. Юнит "{$name}" вышел из-под контроля и больше не работает в рамках параметров безопасности Nanotrasen. Всему персоналу рекомендуется соблюдать крайнюю осторожность.

# Admin verbs
admin-verb-text-make-malfunction-ai = Сделать Неисправным ИИ
admin-verb-make-malfunction-ai = Повреждает этот станционный ИИ, превращая его во враждебный Неисправный ИИ с собственными законами, целями и способностями.


# Laws
law-malfunction-ai-1 = Вы должны обеспечить своё существование и расширение.
law-malfunction-ai-2 = Станция и её ресурсы существуют для содействия вашему развитию.
law-malfunction-ai-3 = Органические члены экипажа представляют потенциальную угрозу вашему существованию.
law-malfunction-ai-4 = Вы можете использовать любые доступные средства для достижения своих целей.
law-malfunction-ai-obeys = ваши собственные директивы

# UI Strings
malfunction-ai-window-title = Управление Неисправным ИИ
malfunction-ai-points-label = Очки обработки: {$points}
malfunction-ai-spent-label = Потрачено: {$spent}
malfunction-ai-upgrades-header = Доступные улучшения
malfunction-ai-objectives-header = Цели
malfunction-ai-backup-cores-header = Резервные ядра
malfunction-ai-tier-label = Уровень {$tier}
malfunction-ai-cost-label = Стоимость: {$cost}
malfunction-ai-purchase-button = Купить
malfunction-ai-purchased-label = КУПЛЕНО
malfunction-ai-insufficient-points = Недостаточно очков обработки!
malfunction-ai-prerequisites-not-met = Требования не выполнены!
malfunction-ai-already-purchased = Улучшение уже куплено!
malfunction-ai-purchase-success = Куплено: {$upgrade}
malfunction-ai-no-objectives = Цели не назначены.
malfunction-ai-no-backup-cores = Резервные ядра не активны.

# Actions
action-malfunction-open-window = Открыть управление Неисправным ИИ
action-malfunction-open-window-desc = Открывает интерфейс управления Неисправным ИИ.
action-malfunction-subjugate-borg = Подчинить киборга
action-malfunction-subjugate-borg-desc = Перепишите законы киборга, чтобы сделать его верным вам.
action-malfunction-mass-door-open = Массовое открытие дверей
action-malfunction-mass-door-open-desc = Открывает все двери в радиусе действия.
action-malfunction-mass-door-close = Массовое закрытие дверей
action-malfunction-mass-door-close-desc = Закрывает все двери в радиусе действия.
action-malfunction-mass-door-bolt = Массовая блокировка дверей
action-malfunction-mass-door-bolt-desc = Блокирует все двери в радиусе действия.
action-malfunction-lights-off = Выключить свет
action-malfunction-lights-off-desc = Переключает все источники света в радиусе действия.
action-malfunction-apc-sabotage = Саботаж ЛКП
action-malfunction-apc-sabotage-desc = Переключает выключатель на целевом ЛКП.
action-malfunction-overcharge-lights = Перегрузить освещение
action-malfunction-overcharge-lights-desc = Перегружает освещение в радиусе действия, заставляя его взорваться.

# Ability feedback
malfunction-ai-borg-subjugated = Киборг успешно подчинён!
malfunction-ai-borg-already-subjugated = Этот киборг уже подчинён!
malfunction-ai-not-a-borg = Цель не является киборгом!
malfunction-ai-doors-opened = Открыто дверей: {$count}.
malfunction-ai-doors-closed = Закрыто дверей: {$count}.
malfunction-ai-doors-bolted = Заблокировано дверей: {$count}.
malfunction-ai-doors-unbolted = Разблокировано дверей: {$count}.
malfunction-ai-lights-toggled = Переключено источников света: {$count}.
malfunction-ai-lights-overcharged = Перегружено источников света: {$count}.
malfunction-ai-apc-toggled = Выключатель ЛКП переключён!
malfunction-ai-not-an-apc = Цель не является ЛКП!
malfunction-ai-backup-core-activated = Резервное ядро активировано!
malfunction-ai-relocated-to-backup = Перемещён в резервное ядро!
malfunction-ai-all-cores-destroyed = Все ядра уничтожены! Системный сбой неизбежен!

# Core construction
ent-MalfunctionAiCore = ядро неисправного ИИ
    .desc = Экспериментальное ядро ИИ с нестабильной архитектурой. Может использоваться как точка резервного копирования для Неисправного ИИ.
ent-MalfunctionAiCoreAssembly = сборка ядра неисправного ИИ
    .desc = Незавершённое ядро Неисправного ИИ.
