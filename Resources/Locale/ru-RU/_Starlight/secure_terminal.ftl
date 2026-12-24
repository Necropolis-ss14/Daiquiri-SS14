## Защищённый командный терминал — строки интерфейса

secure-terminal-window-title = Защищённый терминал
secure-terminal-requests-header = Запросы
secure-terminal-information-header = Информация
secure-terminal-authorization-header = Авторизация

secure-terminal-select-request = Выберите запрос из списка слева, чтобы увидеть подробности.

secure-terminal-request-button = Запрос
secure-terminal-request-button-confirm = Подтвердить?
secure-terminal-authorize-button = Авторизовать
secure-terminal-deny-button = Отклонить / Отмена
secure-terminal-rescind-button = Отозвать
secure-terminal-recall-button = Отозвать арсенал
secure-terminal-recall-locked = { $minutes ->
    [1] Отзыв будет доступен через 1 минуту.
   *[other] Отзыв будет доступен через {$minutes} минут.
}
secure-terminal-used-note = Этот арсенал был окончательно активирован или отозван в этом раунде и больше не может быть развёрнут.
secure-terminal-already-used = Этот ресурс уже был использован в этом раунде, и его нельзя запросить снова.

secure-terminal-auth-waiting = По этому запросу нет активного предложения. Требуемая авторизация:
secure-terminal-auth-desc = Текущее предложение — нет ответа = [color=red]красный[/color], согласен = [color=green]зелёный[/color]:
secure-terminal-awaiting-admin-desc = Полностью авторизовано местным командованием. Ожидание ответа Центрального командования…
secure-terminal-awaiting-member = Ожидание {$label}
secure-terminal-authorized-by-label = Подписано:
secure-terminal-rescind-label = Отозвать

secure-terminal-pending-countdown-label = Истекает через {$minutes} мин {$seconds} с…
secure-terminal-countdown-label = Активация через {$minutes} мин {$seconds} с…

secure-terminal-fee-note = Комиссия за обработку: {$fee}
secure-terminal-salary-note = Изменения зарплат:
secure-terminal-salary-source-everyone = Все
secure-terminal-salary-source-interstellar-trade-guild = Межзвёздная торговая гильдия
secure-terminal-delay-note = { $minutes ->
    [1] Прибытие: через 1 минуту после авторизации.
   *[other] Прибытие: через {$minutes} минут после авторизации.
}
secure-terminal-delay-note-immediate = Вступает в силу сразу после авторизации.

secure-terminal-requires-no-war-note = Отключено во время военной операции.
secure-terminal-requires-war-note = Доступно только во время военной операции.
secure-terminal-requires-alert-note = Требуется активный уровень тревоги «{$level}».
secure-terminal-alert-time-remaining = { $minutes ->
    [1] Уровень тревоги должен быть активен ещё 1 минуту, прежде чем это можно будет запросить.
   *[other] Уровень тревоги должен быть активен ещё {$minutes} минут, прежде чем это можно будет запросить.
}
secure-terminal-on-cooldown-note = { $minutes ->
    [1] На перезарядке — будет доступно через 1 минуту.
   *[other] На перезарядке — будет доступно через {$minutes} минут.
}
secure-terminal-requires-alert-suffix = Требуется: {$level}
secure-terminal-requires-war-suffix = Требуется: военная операция

secure-terminal-reason = Укажите причину запроса:

## Сервер → глобальные объявления

secure-terminal-proposal-created = {$request} запрошено и ожидает совместной авторизации.
secure-terminal-proposal-created-reason = {$request} запрошено и ожидает совместной авторизации. Причина: {$reason}
secure-terminal-proposal-denied = Запрос {$request} отменён.
secure-terminal-proposal-denied-cc = Запрос {$request} отклонён Центральным командованием.
secure-terminal-proposal-cancelled-by = Защищённый терминал — {$actor} отменил запрос {$request}.
secure-terminal-proposal-rescinded-by = Защищённый терминал — запрос {$request} был отозван: {$rescinders}.
secure-terminal-radio-proposal = Предложен запрос {$request}. Подойдите к ближайшему устройству авторизации по ключ-карте, чтобы авторизовать или отклонить его.
secure-terminal-radio-proposal-reason = Предложен запрос {$request}. Подойдите к ближайшему устройству авторизации по ключ-карте, чтобы авторизовать или отклонить его. Причина: {$reason}
secure-terminal-radio-denied = Запрос {$request} отменён.
secure-terminal-activation-countdown = {$request} полностью авторизовано.
    Активация через {$minutes} минут.
    Зарплата станции была снижена из-за расходов на мобилизацию.
secure-terminal-unknown-job = Неизвестно

## Всплывающие сообщения

secure-terminal-no-station = Для этой консоли не найдена станция.
secure-terminal-request-denied = Доступ запрещён.
secure-terminal-authorize-denied = У вас нет необходимого уровня допуска, чтобы подписать этот запрос.
secure-terminal-requires-war = Этот запрос доступен только после официального объявления военной операции.
secure-terminal-wrong-alert = Текущий уровень тревоги не соответствует требованиям этого запроса.
secure-terminal-alert-not-long-enough = Уровень тревоги активен недостаточно долго для авторизации. Подождите и попробуйте снова.
secure-terminal-recall-too-soon = Арсенал развёрнут недостаточно долго для отзыва. Пожалуйста, подождите.
secure-terminal-on-cooldown = Этот запрос на перезарядке.
secure-terminal-already-pending = Предложение по этому запросу уже ожидает рассмотрения.
secure-terminal-already-active = Другой запрос уже ожидает рассмотрения или активируется. Дождитесь его завершения, прежде чем создавать новый.
secure-terminal-no-active-proposal = По этому запросу не найдено активного предложения.
secure-terminal-already-authorized = Вы уже авторизовали это предложение.
secure-terminal-already-activated = Этот терминал уже авторизовал это предложение.
secure-terminal-auth-note = Этот терминал предназначен только для авторизации.
secure-terminal-authorized-by = Внимание — запрос {$request} авторизован. Авторизовано: {$signatories}.
secure-terminal-armory-recalled = Отдан приказ об отзыве {$request}. Развёртывание арсенала отменено.
secure-terminal-awaiting-admin = Внимание — запрос {$request} отправлен. Ожидание авторизации Центральным командованием.
secure-terminal-admin = Запрос одобрения администратора для: {$request}
                        Причина: {$reason}
                        Используйте всплывающее окно или AGhost (интерфейс связи), чтобы одобрить/отклонить.
                        Закрытие всплывающего окна НЕ отклонит запрос.
secure-terminal-admin-approval-title = Одобрение администратора защищённого терминала
secure-terminal-admin-approval-request = Запрос: {$request}
secure-terminal-admin-approval-description = Действие: {$description}
secure-terminal-admin-approval-reason = Причина: {$reason}
secure-terminal-admin-approval-authorized-by = Подписано:
secure-terminal-admin-approval-approve = Одобрить
secure-terminal-admin-approval-deny = Отклонить
secure-terminal-authorized-by-central-command = Центральное командование подписало этот запрос.
secure-terminal-authorized-by-central-command-deferred = Центральное командование передало полномочия командованию станции.

## Названия и описания запросов

secure-terminal-ai-leadership-name = Руководство ИИ
secure-terminal-captain-and-ntrep-name = Капитан и представитель NanoTrasen
secure-terminal-captain-name = Капитан
secure-terminal-captain-or-ntrep-name = Капитан или представитель NanoTrasen
secure-terminal-chief-medical-officer-name = Главный врач
secure-terminal-civilian-leadership-name = Гражданское руководство
secure-terminal-command-name = Командование
secure-terminal-engineering-leadership-name = Руководство инженерного отдела
secure-terminal-head-of-security-name = Глава службы безопасности
secure-terminal-med-and-science-leadership-name = Руководство медицинского и научного отделов
secure-terminal-medical-leadership-name = Руководство медицинского отдела
secure-terminal-research-director-name = Научный руководитель
secure-terminal-security-and-command-name = Служба безопасности и командование
secure-terminal-security-leadership-name = Руководство службы безопасности
secure-terminal-security-name = Служба безопасности

secure-terminal-warops-security-name = Группа ядерного реагирования
secure-terminal-warops-security-desc = Развёртывает отряд СБ ОБР, специализирующийся на военных операциях. Доступно только во время военной операции.
                                       Используйте, когда станция подвергается прямому вооружённому нападению во время объявленной военной операции.
secure-terminal-warops-security-announcement = Отряд экстренного реагирования — специализированный отряд СБ — авторизован и направляется к вам. Ожидаемое прибытие: 50 минут.

secure-terminal-ert-security-name = СБ ОБР
secure-terminal-ert-security-desc = Развёртывает отряд СБ ОБР.
secure-terminal-ert-security-announcement = Отряд экстренного реагирования — отряд СБ — авторизован и направляется к вам. Ожидаемое прибытие: 5 минут.

secure-terminal-ert-engineering-name = Инженерный ОБР
secure-terminal-ert-engineering-desc = Развёртывает инженерный отряд ОБР для помощи с критической инфраструктурой станции.
    Рекомендуется, когда станция пострадала от катастрофических структурных, атмосферных или энергетических отказов, которые невозможно устранить силами станции.
secure-terminal-ert-engineering-announcement = Отряд экстренного реагирования — инженерный отряд — авторизован и направляется к вам. Ожидаемое прибытие: 5 минут.

secure-terminal-ert-medical-name = Медицинский ОБР
secure-terminal-ert-medical-desc = Развёртывает медицинский отряд ОБР для сортировки массовых пострадавших и экстренной хирургии.
    Рекомендуется, когда медицинский отдел станции перегружен, недееспособен или уничтожен.
secure-terminal-ert-medical-announcement = Отряд экстренного реагирования — медицинский отряд — авторизован и направляется к вам. Ожидаемое прибытие: 5 минут.

secure-terminal-ert-janitorial-name = Уборочный ОБР
secure-terminal-ert-janitorial-desc = Развёртывает уборочный отряд ОБР для опасной очистки и восстановления станции.
    Рекомендуется после крупномасштабного биологического, химического или экологического загрязнения, требующего быстрой дезактивации.
secure-terminal-ert-janitorial-announcement = Отряд экстренного реагирования — уборочный отряд — авторизован и направляется к вам. Ожидаемое прибытие: 5 минут.

secure-terminal-ert-chaplain-name = Капеллан ОБР
secure-terminal-ert-chaplain-desc = Развёртывает капеллана ОБР для поддержания морального духа экипажа и проведения последних обрядов.
    Оказывает пастырскую поддержку и поддерживает моральный дух экипажа во время затяжных чрезвычайных ситуаций.
secure-terminal-ert-chaplain-announcement = Отряд экстренного реагирования — капелланство — авторизован и направляется к вам. Ожидаемое прибытие: 5 минут.

secure-terminal-ert-cburn-name = ОБР CBURN
secure-terminal-ert-cburn-desc = Развёртывает отряд ОБР CBURN.
secure-terminal-ert-cburn-announcement = Отряд экстренного реагирования — отряд CBURN — авторизован и направляется к вам. Ожидаемое прибытие: 15 минут.

secure-terminal-code-gamma-name = Код ГАММА
secure-terminal-code-gamma-desc = Повышает уровень тревоги станции до [color=palevioletred]ГАММА[/color]. Военное положение — всех гражданских служба безопасности должна сопроводить в безопасные зоны.
    Служба безопасности должна быть вооружена постоянно. Все гражданские обязаны явиться к ближайшему главе отдела и быть сопровождены в безопасное место. Активируется аварийное освещение.
secure-terminal-code-gamma-announcement = Внимание! Вскоре будет введён код ГАММА. Военное положение будет введено в действие. Всему экипажу немедленно явиться к ближайшему главе отдела.

secure-terminal-end-gamma-name = Отменить тревогу ГАММА
secure-terminal-end-gamma-desc = Снимает тревогу [color=palevioletred]ГАММА[/color] и возвращает станцию к зелёному коду. Требуется, чтобы ГАММА была активна не менее 10 минут.
secure-terminal-end-gamma-announcement = Код ГАММА снимается. Станция возвращается к обычному режиму работы. Оставайтесь бдительны и ожидайте дальнейших указаний от главы вашего отдела.

secure-terminal-code-psi-name = Код ПСИ
secure-terminal-code-psi-desc = Повышает уровень тревоги станции до [color=mediumpurple]ПСИ[/color]. Обнаружены враждебные синтетические единицы — избегайте несоответствующих киборгов и обратитесь к командному составу.
    Указывает на враждебную или несоответствующую активность киборгов. Всем членам экипажа необходимо избегать неизвестных боргов, держаться группами и обращаться за указаниями к главам отделов.
secure-terminal-code-psi-announcement = Внимание! Командование авторизовало код ПСИ. Силиконовые единицы, не принадлежащие NanoTrasen, определены как активная угроза. Всему экипажу — явиться к ближайшему главе отдела.

secure-terminal-end-psi-name = Отменить тревогу ПСИ
secure-terminal-end-psi-desc = Снимает тревогу [color=mediumpurple]ПСИ[/color] и возвращает станцию к зелёному коду. Требуется, чтобы ПСИ была активна не менее 10 минут.
secure-terminal-end-psi-announcement = Код ПСИ снимается. Обнаруженная синтетическая угроза нейтрализована. Станция возвращается к обычному режиму работы.

secure-terminal-armory-gamma-name = Гамма-арсенал
secure-terminal-armory-gamma-desc = Отправляет [color=palevioletred]Гамма-арсенал[/color] — склад тяжёлого вооружения для ситуаций ГАММА. Одноразовое развёртывание.
                                    Выдаёт усиленное снаряжение службы безопасности уполномоченному персоналу.
secure-terminal-armory-gamma-announcement = Гамма-арсенал авторизован и направляется к вам.

secure-terminal-armory-psi-name = Пси-арсенал
secure-terminal-armory-psi-desc = Отправляет [color=mediumpurple]Пси-арсенал[/color] — антикибернетическое вооружение для ситуаций ПСИ. Одноразовое развёртывание.
                                  Предоставляет инструменты, необходимые для нейтрализации несоответствующих силиконов.
secure-terminal-armory-psi-announcement = Пси-арсенал авторизован и направляется к вам.

secure-terminal-med-pod-name = Аварийная медицинская капсула
secure-terminal-med-pod-desc = Отправляет аварийную медицинскую капсулу — быстро развёртываемую сортировку с хирургическим и реанимационным оборудованием.
    Используйте, когда количество массовых пострадавших превышает медицинские возможности станции.
secure-terminal-med-pod-announcement = Аварийная медицинская капсула авторизована и направляется к вам. Ожидаемое прибытие: 2 минуты.

secure-terminal-itg-salvage-team-name = Команда утилизации МТГ
secure-terminal-itg-salvage-team-desc = Нанимает местную команду утилизации Межзвёздной торговой гильдии для противодействия активным угрозам станции.
    Рекомендуется, когда персонал службы безопасности отсутствует или не может отреагировать без помощи.
secure-terminal-itg-salvage-team-announcement = Местная команда утилизации Межзвёздной торговой гильдии нанята для противодействия активным угрозам станции.

secure-terminal-dismiss-itg-salvage-team-name = Отпустить команду утилизации МТГ
secure-terminal-dismiss-itg-salvage-team-desc = Прекращает контракт о помощи Межзвёздной торговой гильдии и возвращает их команду к стандартным обязанностям.
    Рекомендуется, когда все угрозы станции устранены.
secure-terminal-dismiss-itg-salvage-team-announcement = Контракт Межзвёздной торговой гильдии завершён, и их команда утилизации вернулась к стандартным обязанностям.

secure-terminal-nukerequest-name = Код самоуничтожения
secure-terminal-nukerequest-desc = Запросить коды ядерного самоуничтожения.
                                   Злоупотребление системой ядерных запросов не будет допущено ни при каких обстоятельствах.
                                   Передача не гарантирует ответа.

secure-terminal-code-violet-name = Код Фиолетовый
secure-terminal-code-violet-desc = Объявляет тревогу [color=Violet]Фиолетовый[/color] в ответ на подтверждённую вспышку по всей станции.

secure-terminal-end-violet-name = Отменить фиолетовую тревогу
secure-terminal-end-violet-desc = Снимает тревогу [color=Violet]Фиолетовый[/color] и возвращает станцию к зелёному коду. Требуется, чтобы Фиолетовый был активен не менее 10 минут.

secure-terminal-emergency-maintenance-name = Аварийный доступ в техтоннели
secure-terminal-emergency-maintenance-desc = Предоставить аварийный доступ в техтоннели.
secure-terminal-emergency-maintenance-announcement = Ограничения доступа в техтоннели и к внешним шлюзам сняты.

secure-terminal-end-emergency-maintenance-name = Отозвать аварийный доступ в техтоннели
secure-terminal-end-emergency-maintenance-desc = Отозвать аварийный доступ в техтоннели.
secure-terminal-end-emergency-maintenance-announcement = Ограничения доступа в техтоннели и к внешним шлюзам восстановлены.

secure-terminal-emergency-station-name = Общестанционный аварийный доступ
secure-terminal-emergency-station-desc = Активировать общестанционный аварийный доступ.
secure-terminal-emergency-station-announcement = Из-за продолжающегося кризиса ограничения доступа ко всем шлюзам станции сняты. Законы о нарушении границ по-прежнему действуют, если командный состав не прикажет иначе.

secure-terminal-end-emergency-station-name = Деактивировать общестанционный аварийный доступ
secure-terminal-end-emergency-station-desc = Деактивировать общестанционный аварийный доступ.
secure-terminal-end-emergency-station-announcement = Ограничения доступа ко всем шлюзам станции восстановлены. Обратитесь за помощью к ИИ станции или коллеге, если вы застряли.

secure-terminal-unlock-escape-pods-name = Разблокировать спасательные капсулы
secure-terminal-unlock-escape-pods-desc = Спасательные капсулы будут разблокированы, и экипаж сможет запускать их по своему усмотрению.
secure-terminal-unlock-escape-pods-announcement = Командование авторизовало использование спасательных капсул для эвакуации. Они будут готовы к запуску через 1 минуту.

secure-terminal-ui-veto = Вето
secure-terminal-insufficient-funds = Недостаточно средств. Требуется: { $fee }₡
secure-terminal-fee-held = Удержано { $fee }₡ до авторизации.
