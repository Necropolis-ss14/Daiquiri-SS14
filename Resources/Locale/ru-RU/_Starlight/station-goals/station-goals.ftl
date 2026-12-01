## Консоль

station-goal-console-title = Цели станции
station-goal-console-active-header = Активные цели
station-goal-console-active-count = Занято {$count} из {$max} слотов
station-goal-console-free-slot = Свободный слот цели
station-goal-console-no-station = Эта консоль не подключена к станции.
station-goal-console-offers = Предложено Центральным командованием
station-goal-console-no-offers = У Центрального командования сейчас нет целей для предложения.
station-goal-console-refresh = Новые карты через {$time}
station-goal-console-refresh-paused = Карты заблокированы во время голосования
station-goal-console-vote-hint = Командование может запустить голосование, чтобы выбрать одну из предложенных целей.
station-goal-console-vote-running = Голосование: осталось {$time}, проголосовало {$cast} из {$voters} членов командования
station-goal-console-start-vote = Запустить голосование командования
station-goal-console-print = Напечатать цели
station-goal-console-vote = Голосовать ({$count})
station-goal-console-objectives = Задачи
station-goal-console-reward-department = На каждый счёт отдела
station-goal-console-reward-personal = На каждого члена экипажа
station-goal-console-credits = {$amount} кр
station-goal-console-time-limit = Ограничение времени
station-goal-console-time-left = Осталось времени
station-goal-console-minutes = {$minutes} мин
station-goal-console-unavailable = Пересекается с активной целью или нет свободного слота.
station-goal-console-vote-unavailable = Сейчас не по чему голосовать.
station-goal-console-not-eligible = Голосовать может только командование.
station-goal-console-access-denied = Доступ запрещён.

## Объявления и награды

station-goal-announcement-sender = Центральное командование
station-goal-announcement-activated = Станция приняла новую цель: {$name}. Задействованные отделы: {$departments}. Командование может напечатать полные требования на консоли целей станции.
station-goal-announcement-completed = Цель станции выполнена: {$name}. {$departments} получают {$departmentReward} кредитов на счета своих отделов, а каждый член экипажа этих отделов получает {$personalReward} кредитов.
station-goal-announcement-failed = У цели станции «{$name}» закончилось время, и она была снята.
station-goal-reward-message = Вы получили {$amount} кредитов за выполнение цели станции «{$goal}».

## Печатный лист

station-goal-paper-name = цели станции
station-goal-paper-header = [head=2]Цели станции {$station}[/head]
station-goal-paper-none = У станции нет активных целей.
station-goal-paper-goal = [head=3]{$name}[/head]
station-goal-paper-departments = [bold]Отделы:[/bold] {$departments}
station-goal-paper-objectives = [bold]Задачи:[/bold]
station-goal-paper-objective = - {$text} ({$current}/{$target})
station-goal-paper-deadline = [bold]Осталось времени:[/bold] {$minutes} мин
station-goal-paper-rewards = [bold]Награда:[/bold] {$departmentReward} кр на отдел, {$personalReward} кр на члена экипажа

## Цели

station-goal-food-supply-name = Паёк для дивизии НТ
station-goal-food-supply-description = Через сектор проходит дивизия НаноТрейзен, и ей нужна достойная еда. Приготовьте разнообразное меню и отправьте его через снабжение.
station-goal-food-supply-objective = Отправьте {$kinds} разных целых блюд по {$amount} каждого. Нарезка не считается

station-goal-exotic-harvest-name = Экзотический урожай
station-goal-exotic-harvest-description = Центральное командование каталогизирует виды растений. Вырастите и мутируйте как можно больше разных растений и отправьте их через снабжение.
station-goal-exotic-harvest-objective = Отправьте {$kinds} разных видов урожая по {$amount} каждого

station-goal-artifact-shipment-name = Исследование артефактов
station-goal-artifact-shipment-description = Исследовательский отдел хочет инопланетные артефакты. Найдите артефакты, исследуйте их и продайте.
station-goal-artifact-shipment-objective = Отправьте {$amount} инопланетных артефактов

station-goal-bsh-name = Блюспейс-урожай
station-goal-bsh-description = Центральное командование хочет большой выход блюспейс-энергии. Разгоните комбайн до опасных уровней и удержите позиции против всего, что выйдет из порталов.
station-goal-bsh-objective-danger = Удерживайте блюспейс-комбайн на уровне 7 или выше в сумме {$target} секунд
station-goal-bsh-objective-points = Соберите {$target} блюспейс-очков

station-goal-bsa-name = Блюспейс-артиллерия
station-goal-bsa-description = Постройте блюспейс-артиллерию и докажите, что она работает, на испытательном полигоне НаноТрейзен.
station-goal-bsa-instructions = Исследуйте блюспейс-артиллерию, затем напечатайте платы генератора, фузора, ствола и консоли управления. Постройте три машины в один ряд: генератор сзади, фузор в середине, ствол спереди, в помещении площадью не менее 11 на 3 тайла с питанием. Направьте ствол в космос: выстрел уничтожает всё перед собой. Проведите кабель высокого напряжения под фузором. Соедините фузор с генератором, стволом и консолью управления мультитулом, затем нажмите «Собрать» на консоли. Выберите испытательный полигон целью, дайте пушке зарядиться и выстрелите.
station-goal-bsa-objective = Уничтожьте испытательный полигон артиллерии НаноТрейзен

station-goal-meteor-shield-name = Метеоритный щит
station-goal-meteor-shield-description = Центральному командованию надоело латать пробоины. Создайте кольцо защитных спутников, которые сбивают метеориты до того, как они достигнут корпуса.
station-goal-meteor-shield-instructions = Снабжение теперь может заказать спутники метеоритного щита и плату консоли управления. Постройте консоль, вытащите спутники в открытый космос вокруг станции и включите их вручную или с консоли. Каждый спутник покрывает 14 тайлов и требует прямой видимости, поэтому распределяйте их, пока консоль не покажет достаточное покрытие корпуса.
station-goal-meteor-shield-objective = Достигните {$target}% покрытия корпуса станции метеоритным щитом

## Команда

cmd-stationgoal-desc = Управляет целями станции.
cmd-stationgoal-help = Использование: stationgoal list | refresh | vote | activate <goal> | progress <key> [value] | complete <goal> | cancel <goal>
