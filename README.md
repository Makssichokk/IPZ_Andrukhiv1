# Система пошуку та замовлення книг в бібліотеці (Варіант 1)

Клієнт (C#, Avalonia UI / XAML) ↔ TCP ↔ консольний сервер (.NET) ↔ SQLite.
Працює на **Ubuntu** та Windows.

## Запуск на Ubuntu
```bash
# 1. .NET SDK 10 (один раз)
sudo apt update
sudo apt install dotnet-sdk-10.0
#   якщо пакета немає:  sudo snap install dotnet-sdk --classic --channel=10.0

# 2. Сервер (термінал 1) — створить library.db з тестовими даними
cd ~/Downloads/LibrarySystem
dotnet run --project LibraryServer

# 3. Клієнт (термінал 2)
dotnet run --project LibraryClient

# 4. Тести (термінал 3, сервер має працювати)
dotnet run --project LibraryTests
```
Перший запуск завантажує NuGet-пакети (потрібен інтернет).

Облікові записи: `admin / admin123` (бібліотекар), `reader / reader123` (читач).

Переглянути БД: `sudo apt install sqlite3`, далі `sqlite3 -header -column LibraryServer/library.db "SELECT * FROM Orders;"`.
Почати з чистої БД: зупинити сервер і видалити `LibraryServer/library.db*`.

## VS Code
Встановити розширення **C# Dev Kit**, відкрити папку `LibrarySystem`, запускати командами вище у вбудованому терміналі (Ctrl+`).

## Структура
| Проєкт | Призначення |
|---|---|
| `LibraryServer` | Консольний TCP-сервер (порт 8888), API команд, SQLite (Microsoft.Data.Sqlite) |
| `LibraryClient` | Клієнт на Avalonia UI: XAML, Data Binding, діалогові вікна, стилі в `Styles.axaml` |
| `LibraryTests` | 18 автоматизованих інтеграційних тестів по TCP |
| `Diagrams` | UML-діаграми: вихідні `*.puml` (PlantUML) та PNG |

## Протокол
Запит: `COMMAND\targ1\targ2...\n`. Відповідь: `OK\t<N>\n` + N рядків з полями через `\t`, або `ERR\t<повідомлення>\n`.

| Команда | Параметри | Результат |
|---|---|---|
| PING | — | PONG, час сервера |
| REGISTER | login, password, fullName | id, login, fullName, role |
| LOGIN | login, password | id, login, fullName, role |
| GENRES | — | список жанрів |
| SEARCH | text, genre, onlyAvailable(0/1) | список книг |
| BOOK | bookId | книга |
| ORDER | userId, bookId, days | id замовлення |
| MYORDERS | userId | замовлення користувача |
| CANCEL | userId, orderId | CANCELLED |
| ALLORDERS* | librarianId | усі замовлення |
| RETURN* | librarianId, orderId | RETURNED |
| ADDBOOK* | librarianId, title, author, genre, year, isbn, copies | id книги |
| STATS | — | книг, примірників, доступно, користувачів, активних замовлень |

\* — лише для ролі `librarian`.
