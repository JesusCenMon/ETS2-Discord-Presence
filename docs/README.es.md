<div align="center">
  <img src="../assets/logo.png" alt="Emblema de ETS2 Discord Presence" width="88" height="88" />
  <h1>ETS2 Discord Presence</h1>
  <p><strong>Comparte tus viajes de Euro Truck Simulator 2 automáticamente en Discord.</strong><br/>Rutas de carga, viajes en autocar (Coaches), banderas de países, mapa de telemetría en vivo, diario de viajes, overlay para OBS y 13 temas oficiales de ETS2 en un único ejecutable portátil para Windows.</p>

  <p>
    <a href="https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest/download/ETS2DiscordPresence.exe">
      <img src="https://img.shields.io/github/v/release/JesusCenMon/ETS2-Discord-Presence?style=for-the-badge&logo=github&color=7baee0&label=Descargar" alt="Última versión" />
    </a>
    <img src="https://img.shields.io/badge/Windows-10%20%2F%2011%20x64-151923?style=for-the-badge&logo=windows" alt="Windows 10/11 x64" />
    <img src="https://img.shields.io/badge/.NET%2010-WebView2-151923?style=for-the-badge&logo=dotnet" alt=".NET 10 WebView2" />
    <a href="../LICENSE">
      <img src="https://img.shields.io/badge/Licencia-MIT-3e6b58?style=for-the-badge" alt="Licencia MIT" />
    </a>
  </p>

  <p>
    <a href="../README.md">English</a> · <strong>Español</strong>
    &nbsp;|&nbsp;
    <a href="https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest"><strong>Descargar ETS2DiscordPresence.exe</strong></a>
    &nbsp;·&nbsp;
    <a href="#capturas">Capturas</a>
    &nbsp;·&nbsp;
    <a href="#funciones">Funciones</a>
    &nbsp;·&nbsp;
    <a href="#seguridad-y-smartscreen">Seguridad</a>
  </p>
</div>

<br/>

<p align="center">
  <img src="../assets/screenshots/home.png" alt="ETS2 Discord Presence — Panel principal con fondo Nordic Horizons" width="100%" />
</p>

---

## ¿Qué ofrece ETS2 Discord Presence?

- **Conexión automática al 100 % con Discord** — Incluye su propio Application ID público (`1568840287428808846`) embebido en la app. Abre Discord de escritorio y ETS2 y tu actividad se mostrará sin registrar claves manuales.
- **Interfaz inspirada en ETS2 1.50+** — Diseñada con el mismo lenguaje visual plano y técnico del juego moderno de SCS Software: barra superior de estado, fondo oficial a pantalla completa en Inicio, tarjetas angulares (`2 px`) con franjas de acento, botón principal estilo *DRIVE* y barra inferior de navegación. Minimiza limpiamente a la bandeja suspendiendo WebView2 mientras conduces.
- **13 temas visuales oficiales de ETS2** — Incluye **Nordic Horizons** integrado offline dentro del `.exe`, más 12 carátulas oficiales descargadas bajo demanda y cacheadas localmente (*Islandia*, *Isla de Irlanda*, *Coaches*, *Grecia*, *Balcanes Occidentales*, *Iberia*, *Road to the Black Sea*, *Beyond the Baltic Sea*, *Italia*, *Vive la France!*, *Scandinavia* y *Special Transport*) que transforman el fondo, el cristal translúcido y el acento de toda la ventana.
- **Soporte para entregas y autocares (Coaches)** — Lee automáticamente la telemetría local mediante [RenCloud scs-sdk-plugin](https://github.com/RenCloud/scs-sdk-plugin/releases/tag/V.1.12.1) y `coach-telemetry.dll`: carga, origen → destino, distancia restante, hora estimada de llegada, velocidad, combustible, modelo del vehículo y portadas con bandera por país.
- **Mapa europeo interactivo y diario de viajes** — Mapa en `<canvas>` con zoom/arrastre, bitácora con filtros y exportación CSV y analíticas de los últimos 14 días.
- **Editor de estado en 4 fases** — Personaliza el texto superior e inferior por fase (*Conducción libre*, *Entrega de carga*, *Autobús / Coach* y *En pausa*), con modos *Normal / Streamer / Discreto* y cambio instantáneo entre **EN / ES**.

---

## Capturas

<table>
  <tr>
    <td width="50%">
      <strong>Galería de 13 temas oficiales de ETS2</strong><br/>
      <img src="../assets/screenshots/themes.png" alt="Temas oficiales de ETS2" />
    </td>
    <td width="50%">
      <strong>Diario de viajes y analíticas</strong><br/>
      <img src="../assets/screenshots/trip-journal.png" alt="Diario de viajes y bitácora" />
    </td>
  </tr>
  <tr>
    <td width="50%">
      <strong>Editor de estado y vista previa en tiempo real</strong><br/>
      <img src="../assets/screenshots/status-editor.png" alt="Editor de estado" />
    </td>
    <td width="50%">
      <strong>Ejemplos de portadas de país y autocar en Discord</strong><br/><br/>
      <table>
        <tr>
          <td><img src="../assets/discord/countries/no-es.jpg" alt="Noruega camión" width="120" /><br/><sub>Noruega · Carga</sub></td>
          <td><img src="../assets/discord/countries/es-es.jpg" alt="España camión" width="120" /><br/><sub>España · Carga</sub></td>
          <td><img src="../assets/discord/coaches/fr-es.jpg" alt="Francia autocar" width="120" /><br/><sub>Francia · Autocar</sub></td>
        </tr>
      </table>
      <sub>Puedes usar la interfaz en español o inglés y elegir por separado el idioma mostrado en Discord.</sub>
    </td>
  </tr>
</table>

---

## Inicio rápido

1. Descarga **`ETS2DiscordPresence.exe`** desde la sección [**Releases**](https://github.com/JesusCenMon/ETS2-Discord-Presence/releases/latest).
2. Ejecuta **`ETS2DiscordPresence.exe`** directamente (no requiere instalar .NET por separado).
3. Asegúrate de tener **Discord de escritorio** abierto y abre **Euro Truck Simulator 2**.
4. Al cerrar la ventana principal, la app se minimiza a la **bandeja del sistema de Windows** sin ocupar recursos al conducir.

## Seguridad y SmartScreen

- **Privacidad local:** Toda la lectura de memoria compartida, el diario de viajes, las grabaciones y el OCR opcional de mapas/fotos se ejecutan localmente en tu PC.
- **Verificación:** Puedes comprobar el hash exacto publicado en `SHA256SUMS.txt` mediante:
  ```powershell
  Get-FileHash .\ETS2DiscordPresence.exe -Algorithm SHA256
  ```
- Consulta [`SECURITY.md`](../SECURITY.md) para ver nuestra política de seguridad y firma de código con **SignPath.io / SignPath Foundation**.

## Última versión · v1.2.0

- **Experiencia de escritorio más ligera y fiel a ETS2:** Sustituido el dock inferior pesado por una barra superior unificada de `44 px` (`Inicio`, `Viaje en vivo`, `Diario de viajes`, `Editor de estado`, `Temas` + accesos compactos a `Ajustes`, `FAQ`, `Ayuda`, `Acerca de`, `EN/ES`, `Bandeja` y `Salir`), tipografía y bordes finos de `1 px`, etiquetas en *Sentence case* y cifras tabulares estilo cuadro de camión (`Bahnschrift`) con unidades atenuadas.
- **Inicio despejado y flujos más intuitivos:** Unificado el estado de conexión en una sola píldora superior, tarjetas clicables en Inicio, barra flotante de demo, interruptores delgados en Controles/Editor/Ajustes, controles flotantes en el mapa de Viaje en vivo, pestañas *Modo rápido / Plantillas personalizadas* en el Editor y filtro offline/descargable en Temas.
- Consulta [`CHANGELOG.es.md`](CHANGELOG.es.md) para el detalle completo.
