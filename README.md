# libCompEmp

Практическая работа по дисциплине «Поддержка и тестирование программных модулей».

## Структура решения

- `src/libCompEmp` — библиотека классов.
- `src/CEConsole` — консольное приложение.
- `tests/libCompEmp.Tests` — модульные тесты xUnit.

## Запуск

Откройте `libCompEmp.sln` в Visual Studio 2022 с установленным SDK .NET 9.0 или используйте команды из корневой папки:

```bash
dotnet restore libCompEmp.sln
dotnet build libCompEmp.sln -c Release
dotnet test libCompEmp.sln -c Release --collect:"XPlat Code Coverage"
dotnet run --project src/CEConsole/CEConsole.csproj
```

Сопроводительная записка, отчёт и материалы к защите находятся в корне репозитория.
