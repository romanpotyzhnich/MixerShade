# MixerShade

Редактор Slang-шейдерів і сцена перегляду на базі Vulkan (`MixerGL` / `MixerGLDotNet`).

## Вимоги

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) (`net10.0`)
- Відеодрайвер із підтримкою **Vulkan 1.3**
- **Vulkan SDK** (потрібний для шарів валідації `VK_LAYER_KHRONOS_validation`, які увімкнені під час запуску в `Program.cs`)
- Доступ до NuGet для відновлення пакета `Slangc.NET` (та тестових пакетів xUnit)

> Нативні бібліотеки `external/MixerGLDotNet.dll`, `external/libMixerGL.dll` (`win-x64`) та `external/libMixerGL.so` (`linux-x64`) уже включені в репозиторій.

## Збірка

```bash
git clone <url-репозиторію>
cd MixerShade
dotnet restore MixerShade.csproj
dotnet build MixerShade.csproj
```

Для збірки у конфігурації `Release`:

```bash
dotnet build MixerShade.csproj -c Release
```

Для збірки під Linux (`linux-x64`):

```bash
dotnet build MixerShade.csproj -r linux-x64
```

## Запуск

```bash
dotnet run --project MixerShade.csproj
```

Або під Linux:

```bash
dotnet run --project MixerShade.csproj -r linux-x64
```

Після запуску в каталозі виконання також створюється файл журналу `logs/MixerShade.log`.

## Запуск юніт-тестів

```bash
dotnet test MixerShade.Tests/MixerShade.Tests.csproj
```

## Керування у сцені

- **Середня кнопка миші + рух** (над областю `Scene` / `Preview`) — обертання камери
- **Shift + середня кнопка миші + рух** — панорамування камери
- **Колесо миші** — масштабування (зум)
- **W / A / S / D** — переміщення камери, коли фокус не в полі введення ImGui
