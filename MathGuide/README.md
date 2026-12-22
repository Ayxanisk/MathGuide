# MathGuide: приложение на .NET MAUI

Сборка, запуск и структура решения описаны в [README в корне](../README.md),
добавление тем и задач в [docs/CONTENT.md](../docs/CONTENT.md).

- `Pages` и `ViewModels`: экраны. Общие состояния загрузки и ошибки живут в `PageViewModel` и `StateView`.
- `Controls`: шапка, ввод ответа и `MathView`, который показывает формулы через KaTeX.
- `Services`: загрузка контента, настройки, аккаунты, PDF, распознавание фото. Все переходы собраны в `Nav`.
- `Resources/Styles`: палитра, градиенты и стили. Для новых кнопок бери `PrimaryAction` и `SecondaryAction`.
