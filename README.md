# JobTracker API

En modern jobsökningsapplikation för Dalarnas län med realtidsintegration mot Arbetsförmedlingens Platsbanken API.

## 🚀 Funktioner

- **Live Jobsökning**: Hämtar aktuella jobb från Arbetsförmedlingen Platsbanken API
- **Regional Filtrering**: Fokuserad på jobb i Dalarnas län
- **Remote Jobb**: Visar distansjobb från hela Sverige
- **Auto-uppdatering**: Frontend uppdateras var 10:e minut
- **Jobbvarningar**: Bakgrundstjänst kollar efter nya jobb var 30:e minut
- **CRUD API**: Hantera dina jobbansökningar
- **Modern UI**: Professionell gränssnitt med lila/blå gradient design

## 🛠️ Teknisk Stack

- **.NET 9.0** - Web API
- **Entity Framework Core 9.0** - ORM med SQLite
- **AutoMapper 12.0.1** - DTO mapping
- **Swashbuckle.AspNetCore 7.2.0** - API-dokumentation
- **IHostedService** - Bakgrundstjänster
- **HttpClientFactory** - HTTP-klienthantering

## 📦 Installation

1. Klona repositoryt:
```bash
git clone https://github.com/DITT_ANVÄNDARNAMN/JobTracker.Api.git
cd JobTracker.Api
```

2. Återställ NuGet-paket:
```bash
dotnet restore
```

3. Kör migrationer:
```bash
dotnet ef database update
```

4. Starta applikationen:
```bash
dotnet run
```

5. Öppna webbläsaren på: http://localhost:5121

## 🌐 API Endpoints

### Jobsökning
- `GET /api/jobsearch/dalarna?keywords=utvecklare&limit=50` - Jobb i Dalarna
- `GET /api/jobsearch/remote?keywords=developer&limit=50` - Distansjobb

### Ansökningar
- `GET /api/applications` - Lista alla ansökningar
- `POST /api/applications` - Skapa ny ansökning
- `PUT /api/applications/{id}` - Uppdatera ansökning
- `DELETE /api/applications/{id}` - Ta bort ansökning
- `GET /api/applications/stats` - Statistik

## 🎨 UI Features

- Sorterbara jobb (företag, roll, plats)
- Direktlänkar till jobbsökningar på Platsbanken, LinkedIn och Indeed
- Manual och automatisk uppdatering
- Responsive design

## 📝 Licens

MIT License

## 👤 Författare

William - [GitHub](https://github.com/DITT_ANVÄNDARNAMN)
