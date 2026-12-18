---
layout: home
title: Clovance
seo_title: Clovance — Finanzas personales autoalojadas
description: Clovance es una app de finanzas personales self-hosted y open source para registrar y categorizar gastos e ingresos, cuentas, transferencias y préstamos en tu servidor.
lang: es
translation: /
tagline: Tus finanzas personales, en tu propio servidor.
hero_sub: Registra y categoriza gastos e ingresos, gestiona varias cuentas, transfiere entre ellas, controla préstamos y entiende a dónde va tu dinero por categoría, sin renunciar a tu privacidad.
---

Clovance te ayuda a llevar el control de tu dinero sin renunciar a tu privacidad: registra y categoriza gastos e ingresos, gestiona varias cuentas, transfiere entre ellas, controla préstamos y analiza tus patrones de gasto por categoría. **Tus datos se quedan en tu servidor**, no en la nube de nadie, y **no hay suscripción mensual**.

<img src="./images/clovance-screenshot-01.jpg" alt="Vista de transacciones de Clovance con filtro por categoría" width="1280" height="760" decoding="async">

## ✨ ¿Qué puedes hacer con Clovance?

- 📊 **Visión completa de tus finanzas**: saldo por cuenta, movimientos y estadísticas de gasto/ingreso.
- 💸 **Registrar gastos e ingresos** con historial claro y categorizado.
- 🏷️ **Categorías**: crea tus propias categorías de ingreso y gasto (dos niveles, con colores), consulta la categoría de cada movimiento en el listado, filtra transacciones por categoría y descubre a dónde va tu dinero con el desglose por categoría.
- 🏦 **Resumen de cuentas**: consulta el saldo y tipo de cada cuenta, agrupa activos, pasivos y cuentas archivadas y revisa tu patrimonio neto, activos totales y pasivos totales en un solo lugar (efectivo, bancos, tarjetas, ahorro, préstamos e hipotecas).
- 🔁 **Transferencias entre cuentas** sin duplicar movimientos.
- 💳 **Controlar préstamos** y su evolución.
- 📈 **Estadísticas y flujos de caja** para entender a dónde va tu dinero.
- 🌍 **Interfaz en inglés y español.**
- 🔒 **Autenticación segura** (JWT) y datos bajo tu control.

<img src="./images/clovance-screenshot-02.jpg" alt="Panel de resumen de Clovance" width="1280" height="760" loading="lazy" decoding="async">
<img src="./images/clovance-screenshot-03.jpg" alt="Flujo de caja y ranking de cuentas de Clovance" width="1280" height="877" loading="lazy" decoding="async">
<img src="./images/clovance-screenshot-04.jpg" alt="Desglose por categoría de Clovance" width="1280" height="760" loading="lazy" decoding="async">
<img src="./images/clovance-screenshot-05.jpg" alt="Gestión de categorías de Clovance" width="1280" height="900" loading="lazy" decoding="async">
<img src="./images/clovance-screenshot-06.jpg" alt="Formulario de transacción con selector de categoría de Clovance" width="1280" height="900" loading="lazy" decoding="async">
<img src="./images/clovance-screenshot-07.jpg" alt="Resumen de cuentas de Clovance con saldos y totales" width="1280" height="1180" loading="lazy" decoding="async">

## 🔒 Privacidad y self-hosting

- Tus datos financieros **nunca salen de tu entorno**.
- **Sin cuenta en servicios de terceros**, sin telemetría, sin publicidad.
- **Sin suscripción**: una vez instalado, es tuyo.
- Código abierto (Apache 2.0): puedes auditarlo, modificarlo y contribuir.

## 🚀 Instalación en un comando

Solo necesitas Docker.

**Linux / macOS:**
```bash
curl -fsSL https://evaristocuesta.github.io/clovance/install/install.sh | sh
```

**Windows (PowerShell):**
```powershell
irm https://evaristocuesta.github.io/clovance/install/install.ps1 | iex
```

Los scripts también soportan `uninstall` y `update`. Guía completa: [Guía de instalación](./INSTALL.es.html). Configuración manual: [Guía de uso con Docker](./DOCKER_USAGE.es.html).

## ❓ Preguntas frecuentes

**¿Necesito saber programar?** No. Solo instalar Docker y ejecutar el comando.

**¿Puedo usarlo sin email?** Sí. El email es opcional; sin SMTP no se envían invitaciones ni restablecimiento de contraseña, pero la app funciona.

**¿Dónde se guardan mis datos?** En una base de datos PostgreSQL que corre en tu propio servidor/contenedor.

**¿Cómo hago copias de seguridad?** Respaldando el volumen de datos de PostgreSQL (ver [Guía de uso con Docker](./DOCKER_USAGE.es.html)).

**¿Es gratis?** Sí, open source bajo Apache 2.0. Sin costes de licencia.

## 🤝 Comunidad

¿Quieres ayudar? Lee la [Contributing Guide](https://github.com/evaristocuesta/clovance/blob/main/CONTRIBUTING.md). Ideas, bugs y mejoras en los [Issues](https://github.com/evaristocuesta/clovance/issues).

## 📄 Licencia

Apache License 2.0. Ver [LICENSE](https://github.com/evaristocuesta/clovance/blob/main/LICENSE.md).

---

<details markdown="1">
<summary><strong>🛠️ Para desarrolladores</strong></summary>

Stack: .NET 10, .NET Aspire, Angular 22, PostgreSQL, Tailwind/Flowbite.

Desarrollo local:
```bash
cd api/aspire/Clovance.AppHost
dotnet run
```

Build frontend:
```bash
cd frontend
pnpm install --frozen-lockfile
pnpm build
```

Tests: unit (`api/tests/Clovance.UnitTests`), integración con Docker (`api/tests/Clovance.IntegrationTests`), frontend (`pnpm test`).

Publicar versión: `.\scripts\publish-version.ps1 -Version "1.0.0"`.

Imágenes Docker: `ghcr.io/evaristocuesta/clovance/clovance-api` y `.../clovance-frontend`.

Más: [Publicación de Docker](./DOCKER_PUBLISH.es.html) · [Versionado](./VERSIONING_EXAMPLES.es.html).

</details>