Write-Host "Поднимаю PostgreSQL и API в Docker..." -ForegroundColor Cyan
docker compose up -d --wait
if ($LASTEXITCODE -ne 0) {
    Write-Host "Docker не поднялся. Проверь, что Docker Desktop запущен." -ForegroundColor Red
    exit 1
}
Write-Host "Запускаю клиент OnlineStore..." -ForegroundColor Green
dotnet run --project src/OnlineStore.Wpf