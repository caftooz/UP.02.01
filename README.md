# Продажа строительных материалов

Смолин А. С., группа 4ИСИП-423. УП.02.01, вариант № 3. Заказчик — ООО «СтройМатериалы».

[Общий отчёт по практике (PDF)](https://github.com/caftooz/UP.02.01/blob/main/docs/%D0%A1%D0%BC%D0%BE%D0%BB%D0%B8%D0%BD.pdf) · [Материалы варианта](docs/)

## Запуск

1. На Windows с .NET Framework 4.8 и SQL Server Express LocalDB распакуйте [готовую сборку](release/BuildingMaterialsShop-Windows.zip).
2. Откройте `Start.cmd`. Скрипт создаст базу `BuildingMaterialsShop` в экземпляре `(localdb)\MSSQLLocalDB` при первом запуске.
3. Откройте каталог как гость либо войдите под одной из учебных записей.

| Роль | Учебный логин | Учебный пароль |
| --- | --- | --- |
| Администратор | `94d5ous@gmail.com` | `uzWC67` |
| Менеджер | `1diph5e@tutanota.com` | `8ntwUp` |
| Авторизованный клиент | `5d4zbu@tutanota.com` | `rwVDh9` |

## Структура решения

| Путь | Содержимое |
| --- | --- |
| [BicycleShop](BicycleShop/) | Исходники WPF, модель данных и словарь стилей |
| [db](db/) | Скрипт создания БД, сценарий копирования и проверенная копия SQL Server 2022 |
| [images](images/) | Графические ресурсы задания |
| [docs](docs/) | Техническое задание, схемы, тестовые сценарии, скриншоты и протокол восстановления |
| [verification](verification/) | Автоматизированные проверки WPF |
| [evidence/windows.txt](evidence/windows.txt) | Журнал прогона на Windows |

Для работы с исходным кодом выполните `db/schema.sql`, затем откройте `BicycleShop.slnx` в Visual Studio с компонентом «Разработка классических приложений .NET». Для другого экземпляра SQL Server измените `data source` в `BicycleShop/App.config`. Для добавления товара нужно право `IDENTITY_INSERT` на `dbo.Products`.

В именах файлов для сдачи `00` обозначает номер рабочего места.
