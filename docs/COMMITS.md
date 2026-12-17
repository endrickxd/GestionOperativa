# Pauta de commits sugerida

Commits pequeños y con mensajes claros (Conventional Commits):

```powershell
git add .gitignore GestionOperativa.sln src/GestionOperativa.Domain
git commit -m "feat(domain): entidades y reglas de negocio"

git add src/GestionOperativa.Application
git commit -m "feat(application): casos de uso, DTOs y validaciones"

git add src/GestionOperativa.Infrastructure
git commit -m "feat(infrastructure): EF Core, JWT, PDF y datos semilla"

git add src/GestionOperativa.Api
git commit -m "feat(api): controladores, seguridad por rol y manejo de errores"

git add tests
git commit -m "test: pruebas de dominio y validaciones"

git add frontend
git commit -m "feat(web): front Angular con dashboard, inventario y facturacion"

git add README.md docs iniciar.ps1 .github
git commit -m "docs: README, scripts de arranque y CI"
```
