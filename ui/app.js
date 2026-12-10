(() => {
  "use strict";

  const TOKEN = document.querySelector('meta[name="ets2-token"]')?.getAttribute("content") || "";
  let state = null;
  let lang = "en";
  let currentTab = "home";
  let lastThemeId = null;
  let lastToastSeq = 0;
  let mapCities = null;
  let mapCam = { cx: -5000, cz: 5000, zoom: 1, follow: true, dragging: false, lastX: 0, lastY: 0 };

  let journalView = "list";
  let journalPage = 1;
  let journalSelectedId = null;
  let journalSearchTimer = null;

  let editorStage = 1;
  let previewTimer = null;
  let configTimer = null;

  const I18N = {
    en: {
      "nav.home": "Home",
      "nav.trip": "Live Trip",
      "nav.journal": "Trip Journal",
      "nav.editor": "Status Editor",
      "nav.themes": "Themes",
      "nav.settings": "Settings",
      "nav.faq": "FAQ",
      "nav.help": "Help",
      "nav.about": "About",
      "nav.quit": "Quit App",
      "top.tray": "Tray",
      "home.eyebrow": "DISCORD RICH PRESENCE",
      "home.activeSession": "CURRENT SESSION",
      "home.cardHeading": "DISCORD RICH PRESENCE",
      "home.controlsHeading": "DISPATCH CONTROLS",
      "home.demoScenario": "DEMO",
      "home.lastCompleted": "COMPLETED DELIVERY",
      "home.viewJournal": "Open Journal",
      "home.systemEyebrow": "OVERVIEW",
      "home.summaryHeading": "DRIVER LOGBOOK",
      "home.monthlyGoal": "MONTHLY TARGET",
      "action.pauseShare": "Pause Presence",
      "action.resumeShare": "Resume Presence",
      "action.pause15": "Pause 15m",
      "action.pause60": "1h",
      "action.hideDest": "Hide Destination",
      "action.showDest": "Show Destination",
      "action.discreet": "Discreet Mode",
      "action.demo": "Try 1m Demo",
      "action.stopDemo": "Stop Demo",
      "demo.job": "Freight",
      "demo.roam": "Roam",
      "demo.coach": "Coach",
      "demo.paused": "Paused",
      "kpi.route": "Route",
      "kpi.cargo": "Cargo",
      "kpi.distance": "Remaining",
      "kpi.truck": "Vehicle",
      "sys.game": "ETS2",
      "sys.discord": "Discord",
      "sys.theme": "MENU BACKGROUND",
      "stat.trips": "Trips",
      "stat.totalKm": "Total distance",
      "stat.weekKm": "This week",
      "stat.countries": "Countries",
      "trip.mapEyebrow": "EUROPEAN TELEMETRY MAP",
      "trip.mapHeading": "Position & Route",
      "trip.center": "Center",
      "trip.telEyebrow": "LIVE READOUT",
      "trip.waiting": "Waiting for telemetry",
      "trip.cargo": "Cargo",
      "trip.remaining": "Remaining",
      "trip.planned": "Planned",
      "trip.speed": "Speed",
      "trip.location": "Location",
      "trip.vehicle": "Vehicle",
      "trip.fuel": "Fuel",
      "trip.rest": "Next rest",
      "trip.revenue": "Reward",
      "trip.activityEyebrow": "IN-GAME ACTIVITY",
      "screen.auto": "Auto",
      "screen.map": "Map",
      "screen.photo": "Photo",
      "screen.customize": "Garage",
      "journal.eyebrow": "DRIVER LOGBOOK",
      "journal.heading": "Trip Journal",
      "journal.tabList": "Logbook",
      "journal.tabAnalytics": "Analytics",
      "journal.tabTrash": "Trash",
      "journal.searchPh": "Search city, cargo, truck, notes…",
      "journal.allKinds": "All types",
      "journal.deliveries": "Freight",
      "journal.coaches": "Coaches",
      "journal.free": "Free driving",
      "journal.allResults": "All results",
      "journal.delivered": "Delivered",
      "journal.cancelled": "Cancelled",
      "journal.ended": "Session ended",
      "journal.sortDate": "Newest",
      "journal.sortKm": "Distance",
      "journal.sortDuration": "Duration",
      "journal.sortCargo": "Cargo",
      "journal.favOnly": "Favorites",
      "journal.exportCsv": "Export CSV",
      "journal.empty": "No matching trips logged yet. Complete a delivery in ETS2 to record it automatically.",
      "col.route": "Route",
      "col.cargo": "Cargo / Type",
      "col.distance": "Distance",
      "col.time": "Duration",
      "col.result": "Result",
      "col.date": "Finished",
      "pager.prev": "Previous",
      "pager.next": "Next",
      "jd.tags": "Tags",
      "jd.notes": "Notes",
      "jd.favorite": "Favorite",
      "jd.save": "Save",
      "jd.trash": "Trash",
      "jd.restore": "Restore",
      "analytics.daily": "LAST 14 DAYS",
      "analytics.topRoutes": "TOP ROUTES",
      "analytics.topCargoes": "TOP CARGOES",
      "analytics.countries": "COUNTRIES VISITED",
      "editor.eyebrow": "DISCORD CARD",
      "editor.heading": "Status Editor",
      "editor.reset": "Reset",
      "mode.normal": "Normal",
      "mode.stream": "Streamer",
      "mode.private": "Discreet",
      "editor.fieldsHeading": "VISIBLE FIELDS",
      "ed.cargo": "Cargo",
      "ed.route": "Origin → Destination",
      "ed.city": "Nearby city",
      "ed.country": "Country & flag",
      "ed.distance": "Remaining distance",
      "ed.artwork": "Cover image",
      "ed.timer": "Elapsed timer",
      "ed.sessionTimer": "Full session timer",
      "editor.customHeading": "CUSTOM TEMPLATES",
      "ed.enableCustom": "Enable custom text",
      "stage.roam": "Free Roam",
      "stage.delivery": "Delivery",
      "stage.coach": "Coach",
      "stage.paused": "Paused",
      "editor.presets": "Presets:",
      "preset.standard": "Standard",
      "preset.dispatch": "Dispatch",
      "preset.minimal": "Minimalist",
      "editor.line1": "Top line",
      "editor.line2": "Bottom line",
      "editor.previewEyebrow": "LIVE PREVIEW",
      "editor.previewHeading": "Discord Card",
      "ed.bytes1": "Top line length",
      "ed.bytes2": "Bottom line length",
      "ed.tip": "Empty variables separated by · are automatically omitted.",
      "themes.eyebrow": "OFFICIAL ETS2 ARTWORK",
      "themes.heading": "Themes",
      "themes.sub": "Each theme updates the full-screen ETS2 menu background, panel atmosphere, and accent color across the app.",
      "set.eyebrow": "PREFERENCES",
      "set.heading": "Settings",
      "set.tabGeneral": "General",
      "set.tabPrivacy": "Privacy & Alerts",
      "set.tabObs": "OBS Overlay",
      "set.tabData": "Data & Updates",
      "set.appEyebrow": "APP BEHAVIOR",
      "set.distanceUnit": "Units",
      "set.clockFormat": "Clock",
      "set.closeToTray": "Minimize to system tray on close",
      "set.closeToTrayDesc": "Suspends UI while hidden so RAM/CPU stays low while driving.",
      "set.startup": "Start minimized with Windows",
      "set.lowPower": "Low-power polling while idle",
      "set.reduceMotion": "Reduce animations",
      "set.highContrast": "High contrast",
      "set.gameEyebrow": "ETS2 & DRIVER",
      "set.gameFolder": "ETS2 folder",
      "set.pluginStatus": "Telemetry plugin",
      "set.locateGame": "Locate ETS2…",
      "set.retryPlugin": "Verify Plugin",
      "set.openPlugins": "Plugins Folder",
      "set.disableReader": "Pause ETS2 memory reader",
      "set.freeDriveLog": "Log free-driving sessions in Journal",
      "set.driverProfile": "DRIVER PROFILE",
      "set.newDriverPh": "New driver…",
      "set.addDriver": "Switch / Add",
      "set.goalEyebrow": "MONTHLY GOAL",
      "set.goalDeliveries": "Count deliveries",
      "set.privacyEyebrow": "PRIVACY & HOTKEYS",
      "set.hideRoaming": "Hide location in free roaming",
      "set.hideDelivery": "Hide route & city during deliveries",
      "set.pauseHotkey": "Pause hotkey (Ctrl + Alt + F11)",
      "set.destHotkey": "Hide destination hotkey",
      "opt.disabled": "Disabled",
      "set.alertsEyebrow": "SCREENS & ALERTS",
      "set.recognizeMap": "Detect World Map screen",
      "set.ocrNote": "Uses local Windows OCR; images never leave your PC.",
      "set.recognizePhoto": "Detect Photo Mode",
      "set.restNotice": "Rest stop notification",
      "set.reconnectNotice": "Discord reconnect toast",
      "set.fuelThreshold": "Low-fuel alert (%, 0 = off)",
      "set.alertMode": "Mute alerts",
      "opt.never": "Never",
      "opt.duringJobs": "During jobs",
      "opt.always": "Always",
      "obs.eyebrow": "OBS BROWSER SOURCE",
      "obs.enable": "Enable local OBS overlay",
      "obs.desc": "Runs on 127.0.0.1 and ignores paused or demo states.",
      "obs.url": "Overlay URL",
      "obs.copy": "Copy",
      "obs.rotate": "Rotate",
      "obs.showRoute": "Show route",
      "obs.showDist": "Show remaining distance",
      "obs.waiting": "Standby text",
      "obs.styleEyebrow": "STYLE",
      "obs.position": "Alignment",
      "obs.left": "Left",
      "obs.center": "Center",
      "obs.right": "Right",
      "obs.size": "Scale",
      "obs.font": "Font size",
      "obs.opacity": "Opacity",
      "obs.radius": "Corner radius",
      "data.eyebrow": "BACKUPS & STORAGE",
      "data.folder": "Data folder",
      "data.mode": "Mode",
      "data.lastBackup": "Last backup",
      "data.catalog": "City catalog",
      "data.backupNow": "Create Backup…",
      "data.restore": "Restore…",
      "data.openFolder": "Open Folder",
      "data.togglePortable": "Portable Mode",
      "data.importCatalog": "Import City Catalog…",
      "data.resetCatalog": "Reset Catalog",
      "data.autoBackup": "Auto-backup folder",
      "data.chooseFolder": "Choose…",
      "diag.eyebrow": "UPDATES & DIAGNOSTICS",
      "diag.previewChannel": "Include pre-release updates",
      "diag.checkUpdates": "Check Updates",
      "diag.installUpdate": "Download & Update",
      "diag.checkReader": "Check Reader",
      "diag.copyReport": "Copy Diagnostics",
      "faq.eyebrow": "FREQUENTLY ASKED QUESTIONS",
      "faq.heading": "FAQ",
      "help.eyebrow": "TROUBLESHOOTING & SHORTCUTS",
      "help.heading": "Help",
      "about.eyebrow": "DESKTOP CLIENT FOR EURO TRUCK SIMULATOR 2",
      "about.desc": "Lightweight Windows companion for Euro Truck Simulator 2. Reads live SCS Telemetry (freight deliveries, Coaches passenger routes, fuel, cities, countries, and trip analytics) directly on your device with zero manual Discord setup required.",
      "about.github": "GitHub Repository",
      "about.releases": "View Releases",
      "about.openData": "Open Local Data"
    },
    es: {
      "nav.home": "Inicio",
      "nav.trip": "Viaje en vivo",
      "nav.journal": "Diario de viajes",
      "nav.editor": "Editor de estado",
      "nav.themes": "Temas",
      "nav.settings": "Ajustes",
      "nav.faq": "Preguntas (FAQ)",
      "nav.help": "Ayuda",
      "nav.about": "Acerca de",
      "nav.quit": "Salir",
      "top.tray": "Bandeja",
      "home.eyebrow": "DISCORD RICH PRESENCE",
      "home.activeSession": "SESIÓN ACTUAL",
      "home.cardHeading": "DISCORD RICH PRESENCE",
      "home.controlsHeading": "CONTROL DE DESPACHO",
      "home.demoScenario": "DEMO",
      "home.lastCompleted": "ENTREGA COMPLETADA",
      "home.viewJournal": "Abrir Diario",
      "home.systemEyebrow": "RESUMEN",
      "home.summaryHeading": "BITÁCORA DEL CONDUCTOR",
      "home.monthlyGoal": "META MENSUAL",
      "action.pauseShare": "Pausar presencia",
      "action.resumeShare": "Reanudar presencia",
      "action.pause15": "Pausar 15m",
      "action.pause60": "1h",
      "action.hideDest": "Ocultar destino",
      "action.showDest": "Mostrar destino",
      "action.discreet": "Modo discreto",
      "action.demo": "Probar demo 1m",
      "action.stopDemo": "Detener demo",
      "demo.job": "Carga",
      "demo.roam": "Libre",
      "demo.coach": "Autocar",
      "demo.paused": "Pausa",
      "kpi.route": "Ruta",
      "kpi.cargo": "Carga",
      "kpi.distance": "Restante",
      "kpi.truck": "Vehículo",
      "sys.game": "ETS2",
      "sys.discord": "Discord",
      "sys.theme": "FONDO DEL MENÚ",
      "stat.trips": "Viajes",
      "stat.totalKm": "Distancia total",
      "stat.weekKm": "Esta semana",
      "stat.countries": "Países",
      "trip.mapEyebrow": "MAPA EUROPEO DE TELEMETRÍA",
      "trip.mapHeading": "Posición y ruta",
      "trip.center": "Centrar",
      "trip.telEyebrow": "DATOS EN VIVO",
      "trip.waiting": "Esperando telemetría",
      "trip.cargo": "Carga",
      "trip.remaining": "Restante",
      "trip.planned": "Planificado",
      "trip.speed": "Velocidad",
      "trip.location": "Ubicación",
      "trip.vehicle": "Vehículo",
      "trip.fuel": "Combustible",
      "trip.rest": "Descanso",
      "trip.revenue": "Pago",
      "trip.activityEyebrow": "ACTIVIDAD EN EL JUEGO",
      "screen.auto": "Auto",
      "screen.map": "Mapa",
      "screen.photo": "Foto",
      "screen.customize": "Taller",
      "journal.eyebrow": "BITÁCORA",
      "journal.heading": "Diario de viajes",
      "journal.tabList": "Bitácora",
      "journal.tabAnalytics": "Analíticas",
      "journal.tabTrash": "Papelera",
      "journal.searchPh": "Buscar ciudad, carga, camión, notas…",
      "journal.allKinds": "Todos los tipos",
      "journal.deliveries": "Carga",
      "journal.coaches": "Autocares",
      "journal.free": "Conducción libre",
      "journal.allResults": "Todos los resultados",
      "journal.delivered": "Entregado",
      "journal.cancelled": "Cancelado",
      "journal.ended": "Finalizado",
      "journal.sortDate": "Recientes",
      "journal.sortKm": "Distancia",
      "journal.sortDuration": "Duración",
      "journal.sortCargo": "Carga",
      "journal.favOnly": "Favoritos",
      "journal.exportCsv": "Exportar CSV",
      "journal.empty": "Aún no hay viajes registrados. Completa una entrega en ETS2 para guardarla automáticamente.",
      "col.route": "Ruta",
      "col.cargo": "Carga / Tipo",
      "col.distance": "Distancia",
      "col.time": "Duración",
      "col.result": "Resultado",
      "col.date": "Fecha",
      "pager.prev": "Anterior",
      "pager.next": "Siguiente",
      "jd.tags": "Etiquetas",
      "jd.notes": "Notas",
      "jd.favorite": "Favorito",
      "jd.save": "Guardar",
      "jd.trash": "Papelera",
      "jd.restore": "Restaurar",
      "analytics.daily": "ÚLTIMOS 14 DÍAS",
      "analytics.topRoutes": "RUTAS FRECUENTES",
      "analytics.topCargoes": "CARGAS PRINCIPALES",
      "analytics.countries": "PAÍSES VISITADOS",
      "editor.eyebrow": "TARJETA DE DISCORD",
      "editor.heading": "Editor de estado",
      "editor.reset": "Restablecer",
      "mode.normal": "Normal",
      "mode.stream": "Streamer",
      "mode.private": "Discreto",
      "editor.fieldsHeading": "DATOS VISIBLES",
      "ed.cargo": "Carga",
      "ed.route": "Origen → Destino",
      "ed.city": "Ciudad cercana",
      "ed.country": "País y bandera",
      "ed.distance": "Distancia restante",
      "ed.artwork": "Imagen de portada",
      "ed.timer": "Cronómetro",
      "ed.sessionTimer": "Contar sesión completa",
      "editor.customHeading": "PLANTILLAS PERSONALIZADAS",
      "ed.enableCustom": "Personalizar texto",
      "stage.roam": "Libre",
      "stage.delivery": "Entrega",
      "stage.coach": "Autocar",
      "stage.paused": "En pausa",
      "editor.presets": "Preajustes:",
      "preset.standard": "Estándar",
      "preset.dispatch": "Despacho",
      "preset.minimal": "Minimalista",
      "editor.line1": "Primera línea",
      "editor.line2": "Segunda línea",
      "editor.previewEyebrow": "VISTA PREVIA",
      "editor.previewHeading": "Tarjeta de Discord",
      "ed.bytes1": "Longitud línea 1",
      "ed.bytes2": "Longitud línea 2",
      "ed.tip": "Las variables vacías separadas por · se ocultan automáticamente.",
      "themes.eyebrow": "ARTE OFICIAL DE ETS2",
      "themes.heading": "Temas",
      "themes.sub": "Cada tema cambia el fondo completo del menú de ETS2, el tono de los paneles y el color de acento de toda la aplicación.",
      "set.eyebrow": "PREFERENCIAS",
      "set.heading": "Ajustes",
      "set.tabGeneral": "General",
      "set.tabPrivacy": "Privacidad y avisos",
      "set.tabObs": "Overlay OBS",
      "set.tabData": "Datos y versión",
      "set.appEyebrow": "COMPORTAMIENTO",
      "set.distanceUnit": "Unidades",
      "set.clockFormat": "Reloj",
      "set.closeToTray": "Minimizar a la bandeja al cerrar",
      "set.closeToTrayDesc": "Suspende la interfaz al ocultarse para reducir consumo al conducir.",
      "set.startup": "Iniciar minimizado con Windows",
      "set.lowPower": "Bajo consumo al estar inactivo",
      "set.reduceMotion": "Reducir animaciones",
      "set.highContrast": "Alto contraste",
      "set.gameEyebrow": "ETS2 Y CONDUCTOR",
      "set.gameFolder": "Carpeta de ETS2",
      "set.pluginStatus": "Plugin de telemetría",
      "set.locateGame": "Localizar ETS2…",
      "set.retryPlugin": "Verificar plugin",
      "set.openPlugins": "Carpeta plugins",
      "set.disableReader": "Pausar lector de memoria",
      "set.freeDriveLog": "Guardar conducción libre en el Diario",
      "set.driverProfile": "PERFIL DE CONDUCTOR",
      "set.newDriverPh": "Nuevo perfil…",
      "set.addDriver": "Cambiar / Añadir",
      "set.goalEyebrow": "META MENSUAL",
      "set.goalDeliveries": "Contar entregas",
      "set.privacyEyebrow": "PRIVACIDAD Y ATAJOS",
      "set.hideRoaming": "Ocultar ubicación en conducción libre",
      "set.hideDelivery": "Ocultar ruta y ciudad en entregas",
      "set.pauseHotkey": "Atajo de pausa (Ctrl + Alt + F11)",
      "set.destHotkey": "Atajo ocultar destino",
      "opt.disabled": "Desactivado",
      "set.alertsEyebrow": "PANTALLAS Y AVISOS",
      "set.recognizeMap": "Detectar mapa del mundo",
      "set.ocrNote": "Usa el OCR local de Windows; ninguna imagen sale de tu equipo.",
      "set.recognizePhoto": "Detectar modo foto",
      "set.restNotice": "Aviso de descanso próximo",
      "set.reconnectNotice": "Aviso al reconectar Discord",
      "set.fuelThreshold": "Aviso de combustible bajo (%, 0 = no)",
      "set.alertMode": "Silenciar avisos",
      "opt.never": "Nunca",
      "opt.duringJobs": "Durante entregas",
      "opt.always": "Siempre",
      "obs.eyebrow": "FUENTE DE NAVEGADOR OBS",
      "obs.enable": "Activar overlay local para OBS",
      "obs.desc": "Funciona solo en 127.0.0.1 e ignora pausas y demos.",
      "obs.url": "URL para OBS",
      "obs.copy": "Copiar",
      "obs.rotate": "Rotar",
      "obs.showRoute": "Mostrar ruta",
      "obs.showDist": "Mostrar distancia restante",
      "obs.waiting": "Texto en espera",
      "obs.styleEyebrow": "ESTILO",
      "obs.position": "Alineación",
      "obs.left": "Izquierda",
      "obs.center": "Centro",
      "obs.right": "Derecha",
      "obs.size": "Escala",
      "obs.font": "Fuente",
      "obs.opacity": "Opacidad",
      "obs.radius": "Bordes",
      "data.eyebrow": "COPIAS Y ALMACENAMIENTO",
      "data.folder": "Carpeta de datos",
      "data.mode": "Modo",
      "data.lastBackup": "Última copia",
      "data.catalog": "Catálogo de ciudades",
      "data.backupNow": "Crear copia…",
      "data.restore": "Restaurar…",
      "data.openFolder": "Abrir carpeta",
      "data.togglePortable": "Modo portátil",
      "data.importCatalog": "Importar catálogo…",
      "data.resetCatalog": "Restablecer catálogo",
      "data.autoBackup": "Carpeta copias auto",
      "data.chooseFolder": "Elegir…",
      "diag.eyebrow": "ACTUALIZACIONES Y DIAGNÓSTICO",
      "diag.previewChannel": "Incluir versiones preliminares",
      "diag.checkUpdates": "Buscar actualizaciones",
      "diag.installUpdate": "Descargar y actualizar",
      "diag.checkReader": "Comprobar lector",
      "diag.copyReport": "Copiar diagnóstico",
      "faq.eyebrow": "PREGUNTAS FRECUENTES",
      "faq.heading": "Preguntas frecuentes",
      "help.eyebrow": "SOLUCIÓN DE PROBLEMAS Y ATAJOS",
      "help.heading": "Ayuda",
      "about.eyebrow": "CLIENTE DE ESCRITORIO PARA EURO TRUCK SIMULATOR 2",
      "about.desc": "Acompañante ligero para Windows y Euro Truck Simulator 2. Lee la telemetría SCS en tiempo real (entregas, rutas de autocares, combustible, ciudades, países y analíticas) directamente en tu PC y sin configuración manual en Discord.",
      "about.github": "Repositorio en GitHub",
      "about.releases": "Ver versiones",
      "about.openData": "Abrir carpeta de datos"
    }
  };

  const FAQ_ITEMS = {
    en: [
      { q: "How does Discord connection work automatically?", a: "ETS2 Discord Presence includes its public Discord Application ID built in. Keep Discord Desktop open and Rich Presence connects over local IPC with zero manual setup." },
      { q: "How do Themes work?", a: "Nordic Horizons is bundled offline inside the .exe. Selecting any other official ETS2 theme caches its 16:9 artwork locally and updates the background, glass tone, and accent across the entire app." },
      { q: "Does any gameplay data leave my PC?", a: "Never. SCS shared memory is read strictly locally, trip logs live in local JSON files, and optional World Map / Photo Mode detection uses offline Windows OCR." },
      { q: "What happens when I close the window?", a: "Closing minimizes cleanly to the Windows system tray and suspends WebView2 so background CPU and RAM remain minimal while driving. Click Quit App to exit completely." }
    ],
    es: [
      { q: "¿Cómo se conecta automáticamente a Discord?", a: "ETS2 Discord Presence trae integrado su Application ID público. Solo mantén Discord de escritorio abierto y tu estado se conecta por IPC local sin configurar nada manual." },
      { q: "¿Cómo funcionan los Temas?", a: "Nordic Horizons viene integrado offline dentro del .exe. Al elegir cualquier otro tema oficial de ETS2 su carátula 16:9 se cachea en tu equipo y cambia el fondo, la atmósfera del cristal y el acento de toda la app." },
      { q: "¿Se envían mis datos de viaje o capturas a internet?", a: "Nunca. Toda la telemetría se lee en memoria local, el diario se guarda en JSON local y el detector opcional de mapa o modo foto usa el OCR offline de Windows." },
      { q: "¿Qué pasa al cerrar la ventana?", a: "Se oculta a la bandeja del sistema y suspende WebView2 para no gastar recursos mientras conduces. Usa Salir para cerrar la app por completo." }
    ]
  };

  const HELP_CARDS = {
    en: [
      { t: "ETS2 running but Home stays on Waiting", p: "Open Settings → General and click Verify Plugin, then restart ETS2 so scs-telemetry loads inside the game." },
      { t: "Discord shows nothing when connected", p: "Open Discord Settings → Activity Privacy and enable 'Share my detected activity with others'. Use Try 1m Demo on Home to test immediately." },
      { t: "Map / Photo detection", p: "Use Borderless Windowed mode in ETS2 and ensure a Windows OCR language pack is installed in Windows Settings." },
      { t: "Global Hotkeys", p: "Ctrl + Alt + F7/F8/F9 hides your destination when configured; Ctrl + Alt + F11 pauses or resumes Discord presence." }
    ],
    es: [
      { t: "ETS2 está abierto pero aparece En espera", p: "Abre Ajustes → General y pulsa Verificar plugin; luego reinicia ETS2 para que el juego cargue scs-telemetry." },
      { t: "Discord conectado pero sin tarjeta", p: "En Discord → Ajustes → Privacidad de actividad, activa compartir tu actividad detectada. Prueba el botón Demo 1m en Inicio." },
      { t: "Detección de Mapa / Modo foto", p: "Usa ETS2 en Ventana sin bordes y verifica que Windows tenga un idioma OCR instalado." },
      { t: "Atajos globales", p: "Ctrl + Alt + F7/F8/F9 oculta el destino; Ctrl + Alt + F11 pausa o reanuda tu presencia en Discord." }
    ]
  };

  const PRESETS = {
    en: [
      [
        { first: "{status}", second: "{country} · {city} · {truck}" },
        { first: "{cargo}", second: "{route} · {city} · {distance}" },
        { first: "{status}", second: "{route} · {city} · {distance}" },
        { first: "{status}", second: "Euro Truck Simulator 2" }
      ],
      [
        { first: "{status} · {country}", second: "{truck} · {city} · {speed}" },
        { first: "{cargo} · {progress}", second: "{route} · {distance} · {eta}" },
        { first: "{status} · {route}", second: "{truck} · {distance} · {eta}" },
        { first: "{status}", second: "{truck} · {city}" }
      ],
      [
        { first: "{status}", second: "{truck}" },
        { first: "{cargo}", second: "{truck} · {distance}" },
        { first: "{status}", second: "{truck} · {route}" },
        { first: "{status}", second: "{country}" }
      ]
    ],
    es: [
      [
        { first: "{estado}", second: "{país} · {ciudad} · {camión}" },
        { first: "{carga}", second: "{ruta} · {ciudad} · {distancia}" },
        { first: "{estado}", second: "{ruta} · {ciudad} · {distancia}" },
        { first: "{estado}", second: "Euro Truck Simulator 2" }
      ],
      [
        { first: "{estado} · {país}", second: "{camión} · {ciudad} · {velocidad}" },
        { first: "{carga} · {progreso}", second: "{ruta} · {distancia} · {llegada}" },
        { first: "{estado} · {ruta}", second: "{camión} · {distancia} · {llegada}" },
        { first: "{estado}", second: "{camión} · {ciudad}" }
      ],
      [
        { first: "{estado}", second: "{camión}" },
        { first: "{carga}", second: "{camión} · {distancia}" },
        { first: "{estado}", second: "{camión} · {ruta}" },
        { first: "{estado}", second: "{país}" }
      ]
    ]
  };

  const TOKENS_EN = ["status", "cargo", "route", "origin", "destination", "city", "country", "distance", "eta", "progress", "truck", "speed", "fuel"];
  const TOKENS_ES = ["estado", "carga", "ruta", "origen", "destino", "ciudad", "país", "distancia", "llegada", "progreso", "camión", "velocidad", "combustible"];

  function $(id) { return document.getElementById(id); }

  function withToken(url) {
    if (!url) return "";
    const sep = url.includes("?") ? "&" : "?";
    return `${url}${sep}token=${encodeURIComponent(TOKEN)}`;
  }

  async function apiGet(url) {
    const res = await fetch(url, { headers: { "X-ETS2-Token": TOKEN } });
    if (!res.ok) throw new Error(`HTTP ${res.status}`);
    return res.json();
  }

  async function apiPost(url, payload) {
    const res = await fetch(url, {
      method: "POST",
      headers: { "Content-Type": "application/json", "X-ETS2-Token": TOKEN },
      body: JSON.stringify(payload || {})
    });
    return res.json();
  }

  function action(name, extra = {}) { return apiPost("/api/action", { action: name, ...extra }); }
  function saveConfig(patch) { return apiPost("/api/config", patch); }
  function t(key) { return (I18N[lang] && I18N[lang][key]) || I18N.en[key] || key; }

  function fmtDist(km, digits = 0) {
    if (km === null || km === undefined || Number.isNaN(km)) return "—";
    const miles = state?.settings?.miles;
    const v = miles ? km / 1.609344 : km;
    return `${v.toFixed(digits)} ${miles ? "mi" : "km"}`;
  }

  function fmtDur(seconds) {
    const s = Math.max(0, Math.round(seconds || 0));
    const h = Math.floor(s / 3600);
    const m = Math.floor((s % 3600) / 60);
    return h > 0 ? `${h}h ${String(m).padStart(2, "0")}m` : `${m}m`;
  }

  function fmtClock(ms) {
    const s = Math.max(0, Math.floor((ms || 0) / 1000));
    const h = Math.floor(s / 3600);
    const m = Math.floor((s % 3600) / 60);
    const sec = s % 60;
    return h > 0
      ? `${h}:${String(m).padStart(2, "0")}:${String(sec).padStart(2, "0")}`
      : `${String(m).padStart(2, "0")}:${String(sec).padStart(2, "0")}`;
  }

  function showToast(msg) {
    if (!msg) return;
    const host = $("toast-host");
    const el = document.createElement("div");
    el.className = "toast";
    el.textContent = msg;
    host.appendChild(el);
    setTimeout(() => el.remove(), 3200);
  }

  function hexToRgba(hex, alpha) {
    const clean = (hex || "#6cb4f0").replace("#", "");
    const n = parseInt(clean.length === 3 ? clean.replace(/(.)/g, "$1$1") : clean, 16);
    if (Number.isNaN(n)) return `rgba(108, 180, 240, ${alpha})`;
    return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${alpha})`;
  }

  function applyTheme(themeId, themes) {
    const found = (themes || []).find((th) => th.id === themeId) || (themes || [])[0];
    if (found) {
      document.documentElement.style.setProperty("--accent", found.accent);
      document.documentElement.style.setProperty("--warm", found.warm);
      document.documentElement.style.setProperty("--accent-bg", hexToRgba(found.accent, 0.20));
      if (found.tintRgb) {
        document.documentElement.style.setProperty("--tint-rgb", found.tintRgb);
      }
    }
    const targetId = found ? found.id : (themeId || "nordic");
    if (lastThemeId === targetId) return;
    lastThemeId = targetId;
    const url = withToken(`/api/theme-art/${encodeURIComponent(targetId)}`);
    const img = new Image();
    img.onload = () => {
      const fade = $("backdrop-fade");
      const base = $("backdrop");
      fade.style.backgroundImage = `url("${url}")`;
      fade.style.opacity = "1";
      setTimeout(() => {
        base.style.backgroundImage = `url("${url}")`;
        fade.style.opacity = "0";
      }, 420);
    };
    img.src = url;
  }

  function applyTranslations() {
    document.querySelectorAll("[data-i18n]").forEach((el) => {
      el.textContent = t(el.getAttribute("data-i18n"));
    });
    document.querySelectorAll("[data-i18n-placeholder]").forEach((el) => {
      el.setAttribute("placeholder", t(el.getAttribute("data-i18n-placeholder")));
    });
    const navBtn = document.querySelector(`.dock-tile[data-tab="${currentTab}"] span`);
    if (navBtn) $("page-title").textContent = navBtn.textContent;
    document.querySelectorAll(".lang-btn").forEach((b) => b.classList.toggle("active", b.dataset.lang === lang));
    renderStaticHelp();
    renderTokenChips();
  }

  function renderStaticHelp() {
    const faqHost = $("faq-list");
    faqHost.replaceChildren();
    (FAQ_ITEMS[lang] || FAQ_ITEMS.en).forEach((item) => {
      const box = document.createElement("div");
      box.className = "faq-item";
      const q = document.createElement("div");
      q.className = "faq-q";
      q.textContent = item.q;
      const a = document.createElement("div");
      a.className = "faq-a";
      a.textContent = item.a;
      box.append(q, a);
      faqHost.appendChild(box);
    });

    const helpHost = $("help-grid");
    helpHost.replaceChildren();
    (HELP_CARDS[lang] || HELP_CARDS.en).forEach((c) => {
      const card = document.createElement("div");
      card.className = "help-card";
      const h = document.createElement("h3");
      h.textContent = c.t;
      const p = document.createElement("p");
      p.textContent = c.p;
      card.append(h, p);
      helpHost.appendChild(card);
    });

    const aboutHost = $("about-cards");
    aboutHost.replaceChildren();
    const cards = lang === "es"
      ? [
          { t: "Arquitectura 100 % local", p: "Lectura directa de telemetría SCS (RenCloud V1.12.1 + Coach Telemetry), WebView2 en .NET 10, sin rastreo ni servidores externos." },
          { t: "Distribución verificable", p: "Ejecutable único portátil para Windows x64, código abierto MIT y checksums SHA-256 publicados en cada versión." }
        ]
      : [
          { t: "100% Local Architecture", p: "Direct SCS shared-memory reading (RenCloud V1.12.1 + Coach Telemetry) hosted in .NET 10 WebView2 with zero cloud tracking." },
          { t: "Verifiable Distribution", p: "Single portable Windows x64 executable, MIT open-source codebase, and published SHA256SUMS.txt on every GitHub release." }
        ];
    cards.forEach((c) => {
      const card = document.createElement("div");
      card.className = "help-card";
      const h = document.createElement("h3");
      h.textContent = c.t;
      const p = document.createElement("p");
      p.textContent = c.p;
      card.append(h, p);
      aboutHost.appendChild(card);
    });
  }

  function switchTab(tab) {
    currentTab = tab;
    document.querySelectorAll(".dock-tile").forEach((b) => b.classList.toggle("active", b.dataset.tab === tab));
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.toggle("active", p.id === `tab-${tab}`));
    const navBtn = document.querySelector(`.dock-tile[data-tab="${tab}"] span`);
    if (navBtn) $("page-title").textContent = navBtn.textContent;

    if (tab === "trip") {
      ensureMapCities().then(drawLiveMap);
    } else if (tab === "journal") {
      loadJournal();
    } else if (tab === "editor") {
      syncEditorInputsFromState();
      triggerPreview();
    } else if (tab === "themes") {
      if (state) renderThemes(state);
    } else if (tab === "settings") {
      if (state) syncSettingsFromState(state);
      loadDiagnostics();
    }
  }

  function updateState(next) {
    const firstLoad = state === null;
    state = next;
    if (next.language && next.language !== lang) {
      lang = next.language;
      applyTranslations();
    } else if (firstLoad) {
      applyTranslations();
    }

    document.body.classList.toggle("high-contrast", !!next.settings.highContrast);
    document.body.classList.toggle("reduce-motion", !!next.settings.reduceMotion);

    $("brand-version").textContent = `v${next.version || "1.1.0"}`;
    $("about-version").textContent = `v${next.version || "1.1.0"} · Automatic Discord Presence · Local-only telemetry`;
    $("about-logo-img").src = withToken("/api/discord-art/logo.png");
    $("top-phase-pill").textContent = next.runtime.gamePhaseLabel || "";

    applyTheme(next.settings.dlcTheme, next.themes);

    if (next.runtime.toast && next.runtime.toast.seq > lastToastSeq) {
      lastToastSeq = next.runtime.toast.seq;
      showToast(next.runtime.toast.message);
    }

    renderAlertBanner(next);
    renderSidebarMini(next);
    renderHome(next);
    renderLiveTrip(next);
    if (currentTab === "themes" || firstLoad) renderThemes(next);
    if (currentTab === "settings") syncSettingsFromState(next);
    if (currentTab === "editor") syncEditorPresenceSide(next);
  }

  function renderAlertBanner(s) {
    const banner = $("alert-banner");
    const title = $("alert-title");
    const text = $("alert-text");
    const actions = $("alert-actions");
    actions.replaceChildren();

    let msg = null;
    let btnLabel = null;
    let onClick = null;

    if (s.runtime.setupError) {
      title.textContent = lang === "es" ? "Preparación de ETS2 requerida" : "ETS2 setup notice";
      msg = s.runtime.setupError;
      btnLabel = s.runtime.canLocateGame ? t("set.locateGame") : t("set.retryPlugin");
      onClick = () => action(s.runtime.canLocateGame ? "locateGame" : "retryGameSetup");
    } else if (s.runtime.restartNeeded) {
      title.textContent = lang === "es" ? "Reinicia ETS2" : "Restart ETS2";
      msg = lang === "es"
        ? "Se instaló el plugin de telemetría. Reinicia Euro Truck Simulator 2 para activarlo."
        : "The telemetry plugin was installed. Restart Euro Truck Simulator 2 to activate it.";
    } else if (s.runtime.settingsError) {
      title.textContent = lang === "es" ? "Aviso" : "Notice";
      msg = s.runtime.settingsError;
    }

    if (!msg) {
      banner.classList.add("hidden");
      return;
    }
    text.textContent = msg;
    if (btnLabel && onClick) {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "btn btn-primary btn-sm";
      btn.textContent = btnLabel;
      btn.onclick = onClick;
      actions.appendChild(btn);
    }
    banner.classList.remove("hidden");
  }

  function renderSidebarMini(s) {
    const dot = $("mini-dot");
    dot.className = "led " + (s.discord.status === "connected" ? "ok" : s.discord.status === "reconnecting" ? "warn" : "");
    $("mini-title").textContent = s.telemetry
      ? (s.telemetry.onJob ? `${s.telemetry.origin || "?"} → ${s.telemetry.destination || "?"}` : (s.telemetry.countryName || s.runtime.gamePhaseLabel))
      : `ETS2 · ${s.runtime.gamePhaseLabel}`;
    $("mini-sub").textContent = `Discord: ${s.discord.statusLabel}`;
  }

  function renderHome(s) {
    const dot = $("home-discord-dot");
    dot.className = "led " + (s.discord.status === "connected" ? "ok" : s.discord.status === "reconnecting" ? "warn" : "");
    $("home-discord-label").textContent = s.discord.statusLabel;

    const tel = s.telemetry;
    if (tel && tel.onJob) {
      $("hero-plate-route").textContent = `${tel.origin || "—"} → ${tel.destination || "—"}`;
      const parts = [
        tel.coach ? (lang === "es" ? "Autocar" : "Coach") : tel.cargo,
        tel.remainingKm != null ? fmtDist(tel.remainingKm) : null,
        tel.truck || null
      ].filter(Boolean);
      $("hero-plate-sub").textContent = parts.join(" · ");
    } else if (tel) {
      $("hero-plate-route").textContent = tel.countryName || "Euro Truck Simulator 2";
      $("hero-plate-sub").textContent = [tel.city, tel.truck].filter(Boolean).join(" · ") || s.runtime.gamePhaseLabel;
    } else {
      $("hero-plate-route").textContent = "Euro Truck Simulator 2";
      $("hero-plate-sub").textContent = lang === "es"
        ? "Listo para telemetría · Conexión automática con Discord"
        : "Ready for telemetry · Automatic Discord IPC";
    }

    $("home-card-app").textContent = s.presence.activityName || "Euro Truck Simulator 2";
    $("home-card-details").textContent = s.presence.details || (lang === "es" ? "Sin sesión activa" : "No active session yet");
    $("home-card-state").textContent = s.presence.state || (lang === "es" ? "Abre Euro Truck Simulator 2 o prueba la demo de 1m" : "Launch Euro Truck Simulator 2 or try the 1m demo");
    $("home-card-art").src = withToken(s.presence.imageUrl || "/api/discord-art/truck.jpg");

    if (s.presence.startedEpoch) {
      const elapsedSec = Math.max(0, Math.floor(Date.now() / 1000) - s.presence.startedEpoch);
      $("home-card-timer").textContent = lang === "es"
        ? `${fmtClock(elapsedSec * 1000)} transcurrido`
        : `${fmtClock(elapsedSec * 1000)} elapsed`;
      $("home-card-timer").classList.remove("hidden");
    } else {
      $("home-card-timer").classList.add("hidden");
    }

    const pauseActive = s.runtime.paused;
    const shareBtn = $("btn-toggle-share");
    shareBtn.textContent = pauseActive ? t("action.resumeShare") : t("action.pauseShare");

    const pDest = $("btn-private-dest");
    pDest.textContent = s.runtime.privateDestination ? t("action.showDest") : t("action.hideDest");
    pDest.classList.toggle("is-on", s.runtime.privateDestination);

    $("btn-discreet").classList.toggle("is-on", s.runtime.discreet);
    const demoBtn = $("btn-demo");
    demoBtn.textContent = s.runtime.demoActive ? t("action.stopDemo") : t("action.demo");
    demoBtn.classList.toggle("is-on", s.runtime.demoActive);

    $("demo-scenarios").classList.toggle("hidden", !s.runtime.demoActive);
    document.querySelectorAll("#demo-scenarios .seg-btn").forEach((b) => {
      b.classList.toggle("active", b.dataset.demo === s.runtime.demoScenario);
    });

    $("home-kpi-route").textContent = tel?.onJob ? `${tel.origin || "—"} → ${tel.destination || "—"}` : (tel?.countryName || "—");
    $("home-kpi-cargo").textContent = tel?.onJob ? (tel.coach ? (lang === "es" ? "Pasajeros" : "Passengers") : (tel.cargo || "—")) : "—";
    $("home-kpi-distance").textContent = tel?.remainingKm != null ? fmtDist(tel.remainingKm) : "—";
    $("home-kpi-truck").textContent = tel?.truck || "—";

    const comp = s.summary.completedTrip;
    if (comp) {
      $("home-finished-line").textContent = `${comp.origin || "?"} → ${comp.destination || "?"} · ${fmtDist(comp.km)} · ${comp.cargo || t("journal.free")}`;
      $("home-finished-banner").classList.remove("hidden");
    } else {
      $("home-finished-banner").classList.add("hidden");
    }

    $("sys-game").textContent = s.runtime.gameRunning ? (lang === "es" ? "En ejecución" : "Running") : (lang === "es" ? "Cerrado" : "Offline");
    $("sys-discord").textContent = s.discord.statusLabel;

    const activeTheme = (s.themes || []).find((th) => th.id === s.settings.dlcTheme);
    const themeTitle = activeTheme ? (lang === "es" ? activeTheme.nameEs : activeTheme.nameEn) : "Nordic Horizons";
    $("sys-theme-name").textContent = themeTitle;
    $("themes-active-pill").textContent = themeTitle;

    $("stat-total-trips").textContent = String(s.summary.totalTrips);
    $("stat-total-km").textContent = fmtDist(s.summary.totalKm);
    $("stat-week-km").textContent = fmtDist(s.summary.weekKm);
    $("stat-countries").textContent = String(s.summary.countriesCount);

    const goal = s.settings.monthlyGoal || 0;
    if (goal > 0) {
      const val = s.settings.goalDeliveries ? s.summary.monthDeliveries : Math.round(s.summary.monthKm);
      const pct = Math.min(100, Math.round((val / goal) * 100));
      $("home-goal-label").textContent = s.settings.goalDeliveries
        ? `${val} / ${goal} (${pct}%)`
        : `${fmtDist(val)} / ${fmtDist(goal)} (${pct}%)`;
      $("home-goal-bar").style.width = `${pct}%`;
      $("home-goal-wrap").classList.remove("hidden");
    } else {
      $("home-goal-wrap").classList.add("hidden");
    }
  }

  function renderLiveTrip(s) {
    const tel = s.telemetry;
    $("trip-screen-diag").textContent = s.runtime.screenDiagnostic || "";
    document.querySelectorAll("#game-screen-group .seg-btn").forEach((b) => {
      b.classList.toggle("active", (b.dataset.screen || "") === (s.runtime.selectedGameScreen || ""));
    });

    if (!tel) {
      $("trip-status-title").textContent = t("trip.waiting");
      $("trip-origin-city").textContent = "—";
      $("trip-dest-city").textContent = "—";
      $("trip-progress-bar").style.width = "0%";
      $("trip-progress-pct").textContent = "0%";
      $("trip-eta-label").textContent = "ETA —";
      $("trip-val-cargo").textContent = "—";
      $("trip-val-remaining").textContent = "—";
      $("trip-val-planned").textContent = "—";
      $("trip-val-speed").textContent = "—";
      $("trip-val-location").textContent = "—";
      $("trip-val-truck").textContent = "—";
      $("trip-val-fuel").textContent = "—";
      $("trip-val-rest").textContent = "—";
      $("trip-val-revenue").textContent = "—";
    } else {
      $("trip-status-title").textContent = s.runtime.gamePhaseLabel;
      $("trip-origin-city").textContent = tel.origin || (lang === "es" ? "Posición actual" : "Current position");
      $("trip-dest-city").textContent = tel.destination || "—";
      const pct = tel.progress != null ? tel.progress : 0;
      $("trip-progress-bar").style.width = `${pct}%`;
      $("trip-progress-pct").textContent = `${pct}%`;
      $("trip-eta-label").textContent = tel.arrivalTime ? `ETA ${tel.arrivalTime}` : "ETA —";
      $("trip-val-cargo").textContent = tel.coach ? (lang === "es" ? "Pasajeros" : "Passengers") : (tel.cargo || "—");
      $("trip-val-remaining").textContent = tel.remainingKm != null ? fmtDist(tel.remainingKm, 1) : "—";
      $("trip-val-planned").textContent = tel.plannedKm ? fmtDist(tel.plannedKm, 0) : "—";
      const spdVal = tel.speedKph != null ? (s.settings.miles ? `${Math.round(tel.speedKph / 1.609344)} mph` : `${tel.speedKph} km/h`) : "—";
      $("trip-val-speed").textContent = spdVal;
      $("trip-val-location").textContent = [tel.city, tel.countryName].filter(Boolean).join(" · ") || "—";
      $("trip-val-truck").textContent = tel.truck || "—";
      $("trip-val-fuel").textContent = tel.fuelPercent != null ? `${tel.fuelPercent}% (${tel.fuelLitres ?? "—"} L)` : "—";
      $("trip-val-rest").textContent = tel.restMinutes != null ? fmtDur(tel.restMinutes * 60) : "—";
      $("trip-val-revenue").textContent = tel.revenue != null ? `€${tel.revenue.toLocaleString()}` : "—";
    }

    if (currentTab === "trip") drawLiveMap();
  }

  async function ensureMapCities() {
    if (mapCities) return;
    try {
      const res = await apiGet("/api/map/cities");
      mapCities = res.cities || [];
    } catch {
      mapCities = [];
    }
  }

  function setupHiDpiCanvas(canvas) {
    const dpr = window.devicePixelRatio || 1;
    const rect = canvas.getBoundingClientRect();
    const w = Math.max(200, Math.round(rect.width));
    const h = Math.max(180, Math.round(rect.height));
    if (canvas.width !== Math.round(w * dpr) || canvas.height !== Math.round(h * dpr)) {
      canvas.width = Math.round(w * dpr);
      canvas.height = Math.round(h * dpr);
    }
    const ctx = canvas.getContext("2d");
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    return { ctx, w, h };
  }

  function drawLiveMap() {
    const canvas = $("live-map-canvas");
    if (!canvas) return;
    const { ctx, w, h } = setupHiDpiCanvas(canvas);
    const tel = state?.telemetry;
    if (tel && mapCam.follow) {
      mapCam.cx = tel.x;
      mapCam.cz = tel.z;
    }

    ctx.fillStyle = "#090c12";
    ctx.fillRect(0, 0, w, h);

    const scale = 0.0055 * mapCam.zoom;
    const toScreen = (x, z) => [w / 2 + (x - mapCam.cx) * scale, h / 2 + (z - mapCam.cz) * scale];

    const gridStep = 20000;
    const startX = Math.floor((mapCam.cx - (w / 2) / scale) / gridStep) * gridStep;
    const endX = mapCam.cx + (w / 2) / scale;
    const startZ = Math.floor((mapCam.cz - (h / 2) / scale) / gridStep) * gridStep;
    const endZ = mapCam.cz + (h / 2) / scale;
    ctx.strokeStyle = "rgba(255,255,255,0.035)";
    ctx.lineWidth = 1;
    ctx.beginPath();
    for (let gx = startX; gx <= endX; gx += gridStep) {
      const [sx] = toScreen(gx, mapCam.cz);
      ctx.moveTo(sx, 0);
      ctx.lineTo(sx, h);
    }
    for (let gz = startZ; gz <= endZ; gz += gridStep) {
      const [, sy] = toScreen(mapCam.cx, gz);
      ctx.moveTo(0, sy);
      ctx.lineTo(w, sy);
    }
    ctx.stroke();

    const cities = mapCities || [];
    let origPos = null;
    let destPos = null;

    ctx.font = "11px Segoe UI, sans-serif";
    ctx.textBaseline = "middle";
    const labels = [];
    for (const c of cities) {
      const [name, cx, cz] = c;
      if (tel && tel.onJob) {
        if (!origPos && name.toLowerCase() === (tel.origin || "").toLowerCase()) origPos = [cx, cz];
        if (!destPos && name.toLowerCase() === (tel.destination || "").toLowerCase()) destPos = [cx, cz];
      }
      const [sx, sy] = toScreen(cx, cz);
      if (sx < -40 || sx > w + 40 || sy < -20 || sy > h + 20) continue;
      ctx.fillStyle = "rgba(180, 195, 218, 0.36)";
      ctx.beginPath();
      ctx.arc(sx, sy, Math.min(3.2, Math.max(1.5, mapCam.zoom * 1.35)), 0, Math.PI * 2);
      ctx.fill();
      const prio = tel && (name === tel.city || name === tel.origin || name === tel.destination);
      if (prio || mapCam.zoom >= 0.85) {
        labels.push({ name, sx, sy, prio: !!prio });
      }
    }
    labels.sort((a, b) => Number(b.prio) - Number(a.prio));
    const placed = [];
    for (const lbl of labels) {
      const tw = ctx.measureText(lbl.name).width + 10;
      const th = 15;
      const lx = lbl.sx + 6;
      const ly = lbl.sy - th / 2;
      if (!lbl.prio && placed.some((b) => !(lx + tw < b.x || lx > b.x + b.w || ly + th < b.y || ly > b.y + b.h))) continue;
      placed.push({ x: lx, y: ly, w: tw, h: th });
      ctx.fillStyle = lbl.prio ? "rgba(255, 255, 255, 0.94)" : "rgba(218, 226, 240, 0.72)";
      ctx.fillText(lbl.name, lbl.sx + 6, lbl.sy);
    }

    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#6cb4f0";
    const warm = getComputedStyle(document.documentElement).getPropertyValue("--warm").trim() || "#e5a93c";

    if (tel && tel.onJob && destPos) {
      const [dx, dy] = toScreen(destPos[0], destPos[1]);
      const [tx, ty] = toScreen(tel.x, tel.z);
      ctx.save();
      ctx.setLineDash([5, 5]);
      ctx.strokeStyle = hexToRgba(warm, 0.68);
      ctx.lineWidth = 2;
      ctx.beginPath();
      ctx.moveTo(tx, ty);
      ctx.lineTo(dx, dy);
      ctx.stroke();
      ctx.restore();

      ctx.fillStyle = warm;
      ctx.beginPath();
      ctx.arc(dx, dy, 5.5, 0, Math.PI * 2);
      ctx.fill();
    }

    if (tel) {
      const [tx, ty] = toScreen(tel.x, tel.z);
      ctx.fillStyle = hexToRgba(accent, 0.28);
      ctx.beginPath();
      ctx.arc(tx, ty, 13, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = accent;
      ctx.beginPath();
      ctx.arc(tx, ty, 5.5, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "#090c12";
      ctx.lineWidth = 1.5;
      ctx.stroke();
    }

    $("live-map-overlay").textContent = tel
      ? `X ${Math.round(tel.x)} · Z ${Math.round(tel.z)}${tel.city ? " · " + tel.city : ""}`
      : (lang === "es" ? "Mapa interactivo · Arrastra para explorar" : "Interactive map · Drag to explore");
  }

  // JOURNAL
  async function loadJournal() {
    try {
      const params = new URLSearchParams({
        trash: journalView === "trash" ? "1" : "0",
        q: $("journal-search").value.trim(),
        result: $("journal-result").value,
        kind: $("journal-kind").value,
        favorites: $("journal-fav-only").checked ? "1" : "0",
        sort: $("journal-sort").value,
        page: String(journalPage),
        pageSize: "40"
      });
      const data = await apiGet(`/api/journal?${params.toString()}`);
      renderJournalData(data);
    } catch { }
  }

  function renderJournalData(data) {
    $("btn-jview-trash").textContent = `${t("journal.tabTrash")} (${data.trashTotal || 0})`;
    if (journalView === "analytics") {
      renderAnalytics(data.analytics);
      return;
    }

    const tbody = $("journal-tbody");
    tbody.replaceChildren();
    const items = data.items || [];
    $("journal-empty").classList.toggle("hidden", items.length > 0);
    $("journal-count-label").textContent = `${data.total || 0} ${lang === "es" ? "registros" : "entries"}`;
    const maxPage = Math.max(1, Math.ceil((data.total || 0) / (data.pageSize || 40)));
    $("journal-page-label").textContent = `${data.page || 1} / ${maxPage}`;
    $("journal-prev").disabled = (data.page || 1) <= 1;
    $("journal-next").disabled = (data.page || 1) >= maxPage;

    items.forEach((e) => {
      const tr = document.createElement("tr");
      if (e.id === journalSelectedId) tr.classList.add("selected");
      tr.onclick = () => openJournalDetail(e);

      const tdFav = document.createElement("td");
      tdFav.textContent = e.favorite ? "★" : "";
      tdFav.style.color = "var(--warm)";

      const tdRoute = document.createElement("td");
      tdRoute.textContent = e.origin && e.destination ? `${e.origin} → ${e.destination}` : (e.origin || t("journal.free"));

      const tdCargo = document.createElement("td");
      tdCargo.textContent = e.journeyType === "coach" ? t("demo.coach") : (e.cargo || t("journal.free"));

      const tdKm = document.createElement("td");
      tdKm.className = "mono";
      tdKm.textContent = fmtDist(e.km, 1);

      const tdDur = document.createElement("td");
      tdDur.className = "mono";
      tdDur.textContent = fmtDur(e.drivingSeconds);

      const tdRes = document.createElement("td");
      tdRes.textContent = e.result === "delivered" ? t("journal.delivered") : e.result === "cancelled" ? t("journal.cancelled") : t("journal.ended");

      const tdDate = document.createElement("td");
      tdDate.className = "mono small";
      const dt = e.finished || e.started;
      tdDate.textContent = dt ? new Date(dt).toLocaleDateString() : "—";

      tr.append(tdFav, tdRoute, tdCargo, tdKm, tdDur, tdRes, tdDate);
      tbody.appendChild(tr);
    });
  }

  function openJournalDetail(entry) {
    journalSelectedId = entry.id;
    document.querySelectorAll("#journal-tbody tr").forEach((tr) => tr.classList.remove("selected"));
    $("journal-detail").classList.remove("hidden");
    $("jd-title").textContent = entry.origin && entry.destination ? `${entry.origin} → ${entry.destination}` : (entry.cargo || t("journal.free"));

    const meta = $("jd-meta");
    meta.replaceChildren();
    const rows = [
      [t("col.cargo"), entry.cargo || (entry.journeyType === "coach" ? t("demo.coach") : t("journal.free"))],
      [t("col.distance"), fmtDist(entry.km, 1)],
      [t("col.time"), fmtDur(entry.drivingSeconds)],
      [t("kpi.truck"), entry.truck || "—"],
      [t("trip.fuel"), entry.fuelLitres ? `${entry.fuelLitres} L` : "—"],
      [t("analytics.countries"), (entry.countries || []).join(", ") || "—"]
    ];
    rows.forEach(([k, v]) => {
      const r = document.createElement("div");
      r.className = "kv-row";
      const s1 = document.createElement("span"); s1.textContent = k;
      const s2 = document.createElement("span"); s2.textContent = v;
      r.append(s1, s2);
      meta.appendChild(r);
    });

    $("jd-tags").value = entry.tags || "";
    $("jd-notes").value = entry.notes || "";
    $("jd-favorite").checked = !!entry.favorite;

    const isTrash = journalView === "trash";
    $("jd-save").classList.toggle("hidden", isTrash);
    $("jd-delete").classList.toggle("hidden", isTrash);
    $("jd-restore").classList.toggle("hidden", !isTrash);
  }

  function renderAnalytics(an) {
    if (!an) return;
    const canvas = $("analytics-daily-canvas");
    const { ctx, w, h } = setupHiDpiCanvas(canvas);
    ctx.clearRect(0, 0, w, h);
    const series = an.dailySeries || [];
    const maxKm = Math.max(10, ...series.map((d) => d.km));
    const padL = 12, padR = 12, padT = 18, padB = 26;
    const plotW = w - padL - padR;
    const plotH = h - padT - padB;
    const barW = Math.max(8, (plotW / Math.max(1, series.length)) - 6);
    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#6cb4f0";

    series.forEach((d, idx) => {
      const x = padL + idx * (plotW / series.length) + 3;
      const bh = Math.round((d.km / maxKm) * plotH);
      const y = padT + plotH - bh;
      ctx.fillStyle = d.km > 0 ? accent : "rgba(255,255,255,0.08)";
      ctx.fillRect(x, Math.min(y, padT + plotH - 2), barW, Math.max(2, bh));
      if (idx % 3 === 0 || idx === series.length - 1) {
        ctx.fillStyle = "#9aa6b9";
        ctx.font = "10px Consolas, monospace";
        ctx.fillText(d.label, x, h - 8);
      }
    });

    const renderRank = (hostId, list, labelFn, valFn) => {
      const host = $(hostId);
      host.replaceChildren();
      if (!list || list.length === 0) {
        const empty = document.createElement("div");
        empty.className = "muted small";
        empty.textContent = "—";
        host.appendChild(empty);
        return;
      }
      list.forEach((item) => {
        const row = document.createElement("div");
        row.className = "rank-row";
        const a = document.createElement("span"); a.textContent = labelFn(item);
        const b = document.createElement("span"); b.className = "mono"; b.textContent = valFn(item);
        row.append(a, b);
        host.appendChild(row);
      });
    };

    renderRank("analytics-routes", an.topRoutes, (x) => x.route, (x) => `${fmtDist(x.km)} (${x.count})`);
    renderRank("analytics-cargoes", an.topCargoes, (x) => x.cargo, (x) => `${x.count}× · ${fmtDist(x.km)}`);
    renderRank("analytics-countries", an.countries, (x) => `${x.name} (${x.code})`, (x) => `${x.count} ${lang === "es" ? "viajes" : "trips"}`);
  }

  // STATUS EDITOR
  function renderTokenChips() {
    const host = $("ed-token-chips");
    if (!host) return;
    host.replaceChildren();
    const list = (state?.discordLanguage === "es") ? TOKENS_ES : TOKENS_EN;
    list.forEach((tok) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "token-chip";
      btn.textContent = `{${tok}}`;
      btn.onclick = () => insertToken(`{${tok}}`);
      host.appendChild(btn);
    });
  }

  let focusedEditorInput = null;
  function insertToken(tok) {
    const target = focusedEditorInput || $("ed-line1");
    const start = target.selectionStart ?? target.value.length;
    const end = target.selectionEnd ?? target.value.length;
    const cur = target.value;
    const needSep = start > 0 && !cur.slice(0, start).trimEnd().endsWith("·");
    const ins = (needSep ? " · " : "") + tok;
    target.value = cur.slice(0, start) + ins + cur.slice(end);
    target.focus();
    saveTemplatesFromEditor();
  }

  function syncEditorInputsFromState() {
    if (!state) return;
    const s = state.settings;
    document.querySelectorAll("#editor-mode-group .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.mode === s.discordMode));
    document.querySelectorAll("#editor-dlang-group .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.dlang === state.discordLanguage));
    $("ed-showCargo").checked = !!s.showCargo;
    $("ed-showRoute").checked = !!s.showRoute;
    $("ed-showCity").checked = !!s.showCity;
    $("ed-showCountry").checked = !!s.showCountry;
    $("ed-showDistance").checked = !!s.showDistance;
    $("ed-activityImage").checked = !!s.activityImage;
    $("ed-activityTimer").checked = !!s.activityTimer;
    $("ed-sessionTimer").checked = !!s.sessionTimer;
    $("ed-useCustom").checked = !!s.useCustomTemplates;
    $("ed-custom-body").classList.toggle("hidden", !s.useCustomTemplates);

    const pt = (s.phaseTemplates && s.phaseTemplates[editorStage]) || { first: "", second: "" };
    $("ed-line1").value = pt.first || "";
    $("ed-line2").value = pt.second || "";
    renderTokenChips();
  }

  function syncEditorPresenceSide(s) {
    document.querySelectorAll("#editor-mode-group .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.mode === s.settings.discordMode));
    document.querySelectorAll("#editor-dlang-group .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.dlang === s.discordLanguage));
  }

  function saveTemplatesFromEditor() {
    if (!state) return;
    const phases = (state.settings.phaseTemplates || PRESETS.en[0]).map((x) => ({ ...x }));
    phases[editorStage] = { first: $("ed-line1").value, second: $("ed-line2").value };
    state.settings.phaseTemplates = phases;
    clearTimeout(configTimer);
    configTimer = setTimeout(() => {
      saveConfig({ phaseTemplates: phases, useCustomTemplates: $("ed-useCustom").checked });
    }, 220);
    triggerPreview();
  }

  function triggerPreview() {
    clearTimeout(previewTimer);
    previewTimer = setTimeout(async () => {
      if (!state) return;
      try {
        const res = await apiPost("/api/preview", {
          stage: editorStage,
          first: $("ed-line1").value,
          second: $("ed-line2").value,
          useCustom: $("ed-useCustom").checked,
          discordLanguage: state.discordLanguage,
          discordMode: state.settings.discordMode,
          miles: state.settings.miles,
          showCargo: $("ed-showCargo").checked,
          showRoute: $("ed-showRoute").checked,
          showCity: $("ed-showCity").checked,
          showCountry: $("ed-showCountry").checked,
          showDistance: $("ed-showDistance").checked
        });
        $("ed-preview-details").textContent = res.details || "—";
        $("ed-preview-state").textContent = res.state || "";
        $("ed-preview-art").src = withToken(res.imageUrl || "/api/discord-art/truck.jpg");
        const enc = new TextEncoder();
        $("ed-bytes-1").textContent = `${enc.encode(res.details || "").length} / 128`;
        $("ed-bytes-2").textContent = `${enc.encode(res.state || "").length} / 128`;
        const warn = $("ed-token-warn");
        if (res.unknownTokens && res.unknownTokens.length > 0) {
          warn.textContent = (lang === "es" ? "Variables desconocidas: " : "Unknown tokens: ") + res.unknownTokens.join(", ");
          warn.classList.remove("hidden");
        } else {
          warn.classList.add("hidden");
        }
      } catch { }
    }, 90);
  }

  // THEMES GALLERY
  function renderThemes(s) {
    const grid = $("theme-grid");
    grid.replaceChildren();
    const list = s.themes || [];
    const activeId = s.settings.dlcTheme;

    list.forEach((th) => {
      const card = document.createElement("button");
      card.type = "button";
      card.className = "theme-card" + (th.id === activeId ? " active" : "");
      card.onclick = async () => {
        applyTheme(th.id, list);
        await saveConfig({ dlcTheme: th.id });
        showToast((lang === "es" ? th.nameEs : th.nameEn) + (lang === "es" ? " aplicado" : " applied"));
      };

      const thumb = document.createElement("div");
      thumb.className = "theme-thumb";
      const img = document.createElement("img");
      img.loading = "lazy";
      img.alt = th.nameEn;
      img.src = withToken(`/api/theme-art/${encodeURIComponent(th.id)}`);
      const badge = document.createElement("span");
      badge.className = "theme-badge";
      badge.textContent = th.badge;
      thumb.append(img, badge);
      if (th.id === activeId) {
        const tag = document.createElement("span");
        tag.className = "theme-active-tag";
        tag.textContent = lang === "es" ? "ACTIVO" : "ACTIVE";
        thumb.appendChild(tag);
      }

      const body = document.createElement("div");
      body.className = "theme-body";
      const headLine = document.createElement("div");
      headLine.className = "theme-head-line";
      const tTag = document.createElement("div");
      tTag.className = "theme-tag";
      tTag.style.color = th.accent;
      tTag.textContent = lang === "es" ? th.tagEs : th.tagEn;
      const swatch = document.createElement("span");
      swatch.className = "theme-swatch";
      swatch.style.background = th.accent;
      headLine.append(tTag, swatch);

      const tName = document.createElement("div");
      tName.className = "theme-name";
      tName.textContent = lang === "es" ? th.nameEs : th.nameEn;
      const tDesc = document.createElement("div");
      tDesc.className = "theme-desc";
      tDesc.textContent = lang === "es" ? th.descEs : th.descEn;

      body.append(headLine, tName, tDesc);
      card.append(thumb, body);
      grid.appendChild(card);
    });
  }

  // SETTINGS & DIAGNOSTICS
  function syncSettingsFromState(s) {
    const st = s.settings;
    const rt = s.runtime;
    document.querySelectorAll("#set-miles .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.val === String(!!st.miles)));
    document.querySelectorAll("#set-clock12 .seg-btn").forEach((b) => b.classList.toggle("active", b.dataset.val === String(!!st.clock12)));
    $("set-closeToTray").checked = !!st.closeToTray;
    $("set-startsWithWindows").checked = !!st.startsWithWindows;
    $("set-lowPower").checked = !!st.lowPower;
    $("set-reduceMotion").checked = !!st.reduceMotion;
    $("set-highContrast").checked = !!st.highContrast;
    $("set-readerDisabled").checked = !!st.readerDisabled;
    $("set-freeDriveLog").checked = !!st.journalFreeDrive;

    $("set-game-path").textContent = rt.gamePath || (lang === "es" ? "Sin detectar" : "Not detected");
    $("set-plugin-state").textContent = rt.gamePrepared
      ? (rt.restartNeeded ? (lang === "es" ? "Reinicio pendiente" : "Restart needed") : `OK (${rt.bundledReaderVersion})`)
      : (rt.setupError || "Pending");

    const sel = $("set-driver-select");
    sel.replaceChildren();
    const defOpt = document.createElement("option");
    defOpt.value = "";
    defOpt.textContent = lang === "es" ? "Conductor principal" : "Primary driver";
    sel.appendChild(defOpt);
    (st.drivers || []).forEach((d) => {
      const o = document.createElement("option");
      o.value = d; o.textContent = d;
      sel.appendChild(o);
    });
    sel.value = st.driverProfile || "";

    $("set-monthly-goal").value = String(st.monthlyGoal || 0);
    $("set-goal-deliveries").checked = !!st.goalDeliveries;

    $("set-hideRoaming").checked = !!st.hideRoamingLocation;
    $("set-hideDelivery").checked = !!st.hideDeliveryLocation;
    $("set-pauseShortcut").checked = !!st.pauseShortcut;
    $("set-privacyShortcut").value = String(st.privacyShortcut || 0);
    $("set-recognizeMap").checked = !!st.recognizeMap;
    $("set-recognizePhoto").checked = !!st.recognizePhoto;
    $("set-restNotice").checked = !!st.restNotice;
    $("set-reconnectNotice").checked = !!st.reconnectNotice;
    $("set-fuelThreshold").value = String(st.fuelThreshold || 0);
    $("set-alertMode").value = st.alertMode || "normal";

    $("obs-enable").checked = !!st.obs.browser;
    $("obs-url").value = st.obs.url || (st.obs.browser ? "Starting…" : "");
    $("obs-route").checked = !!st.obs.route;
    $("obs-distance").checked = !!st.obs.distance;
    $("obs-waiting").value = st.obs.waiting || "";
    $("obs-position").value = st.obs.position || "left";
    $("obs-size").value = String(st.obs.size || 100);
    $("obs-font").value = String(st.obs.font || 22);
    $("obs-opacity").value = String(st.obs.opacity ?? 93);
    $("obs-radius").value = String(st.obs.radius ?? 8);

    $("data-folder-lbl").textContent = rt.dataFolder;
    $("data-portable-lbl").textContent = rt.portable ? "Portable" : "AppData";
    $("data-last-backup").textContent = rt.lastBackup ? new Date(rt.lastBackup).toLocaleString() : (lang === "es" ? "Nunca" : "Never");
    $("data-catalog-lbl").textContent = st.cityCatalog || (lang === "es" ? "Integrado" : "Built-in");
    $("data-backup-folder").value = st.backupFolder || "";
    $("set-previewUpdates").checked = !!st.previewUpdates;

    const updBtn = $("btn-install-update");
    if (s.update && s.update.available) {
      updBtn.classList.remove("hidden");
      updBtn.textContent = s.update.downloading
        ? `${s.update.progress || 0}%`
        : `${t("diag.installUpdate")} (v${s.update.version})`;
    } else {
      updBtn.classList.add("hidden");
    }
  }

  async function loadDiagnostics() {
    try {
      const diag = await apiGet("/api/diagnostics");
      $("diag-box").textContent = JSON.stringify(diag, null, 2);
    } catch { }
  }

  function wireEvents() {
    document.querySelectorAll(".dock-tile").forEach((btn) => {
      btn.onclick = () => switchTab(btn.dataset.tab);
    });
    window.addEventListener("keydown", (ev) => {
      if (!ev.altKey || ev.ctrlKey || ev.metaKey) return;
      const map = { "1": "home", "2": "trip", "3": "journal", "4": "editor", "5": "themes" };
      if (map[ev.key]) { ev.preventDefault(); switchTab(map[ev.key]); }
    });
    $("mini-status-btn").onclick = () => switchTab(state?.telemetry ? "trip" : "home");
    $("sys-theme").onclick = () => switchTab("themes");
    $("btn-quit").onclick = () => action("quit");
    $("btn-tray").onclick = () => action("hideToTray");

    document.querySelectorAll(".lang-btn").forEach((btn) => {
      btn.onclick = async () => {
        lang = btn.dataset.lang;
        applyTranslations();
        if (state) updateState({ ...state, language: lang });
        await saveConfig({ language: lang });
      };
    });

    $("btn-toggle-share").onclick = () => action("toggleSharing");
    $("btn-pause-15").onclick = () => action("pause15");
    $("btn-pause-60").onclick = () => action("pause60");
    $("btn-private-dest").onclick = () => action("togglePrivateDestination");
    $("btn-discreet").onclick = () => action("toggleDiscreet");
    $("btn-demo").onclick = () => action("toggleDemo", { scenario: state?.runtime?.demoScenario || "job" });
    document.querySelectorAll("#demo-scenarios .seg-btn").forEach((btn) => {
      btn.onclick = () => action("setDemoScenario", { scenario: btn.dataset.demo });
    });
    $("btn-open-journal-from-home").onclick = () => switchTab("journal");

    $("btn-map-center").onclick = () => { mapCam.follow = true; drawLiveMap(); };
    $("btn-map-zoom-in").onclick = () => { mapCam.zoom = Math.min(8, mapCam.zoom * 1.35); drawLiveMap(); };
    $("btn-map-zoom-out").onclick = () => { mapCam.zoom = Math.max(0.25, mapCam.zoom / 1.35); drawLiveMap(); };
    const mapCanvas = $("live-map-canvas");
    mapCanvas.addEventListener("wheel", (ev) => {
      ev.preventDefault();
      mapCam.zoom = Math.max(0.25, Math.min(8, mapCam.zoom * (ev.deltaY < 0 ? 1.18 : 0.85)));
      drawLiveMap();
    }, { passive: false });
    mapCanvas.addEventListener("mousedown", (ev) => {
      mapCam.dragging = true;
      mapCam.follow = false;
      mapCam.lastX = ev.clientX;
      mapCam.lastY = ev.clientY;
    });
    window.addEventListener("mousemove", (ev) => {
      if (!mapCam.dragging) return;
      const scale = 0.0055 * mapCam.zoom;
      mapCam.cx -= (ev.clientX - mapCam.lastX) / scale;
      mapCam.cz -= (ev.clientY - mapCam.lastY) / scale;
      mapCam.lastX = ev.clientX;
      mapCam.lastY = ev.clientY;
      drawLiveMap();
    });
    window.addEventListener("mouseup", () => { mapCam.dragging = false; });

    document.querySelectorAll("#game-screen-group .seg-btn").forEach((b) => {
      b.onclick = () => action("setGameScreen", { screen: b.dataset.screen || "" });
    });

    // Journal
    document.querySelectorAll("[data-jview]").forEach((b) => {
      b.onclick = () => {
        journalView = b.dataset.jview;
        journalPage = 1;
        document.querySelectorAll("[data-jview]").forEach((x) => x.classList.toggle("active", x === b));
        $("journal-list-view").classList.toggle("hidden", journalView === "analytics");
        $("journal-analytics-view").classList.toggle("hidden", journalView !== "analytics");
        $("journal-detail").classList.add("hidden");
        loadJournal();
      };
    });
    $("journal-search").oninput = () => {
      clearTimeout(journalSearchTimer);
      journalSearchTimer = setTimeout(() => { journalPage = 1; loadJournal(); }, 180);
    };
    ["journal-kind", "journal-result", "journal-sort", "journal-fav-only"].forEach((id) => {
      $(id).onchange = () => { journalPage = 1; loadJournal(); };
    });
    $("journal-prev").onclick = () => { if (journalPage > 1) { journalPage--; loadJournal(); } };
    $("journal-next").onclick = () => { journalPage++; loadJournal(); };
    $("btn-journal-export").onclick = () => apiPost("/api/journal", { op: "export" });
    $("jd-close").onclick = () => $("journal-detail").classList.add("hidden");
    $("jd-save").onclick = async () => {
      if (!journalSelectedId) return;
      await apiPost("/api/journal", {
        op: "update",
        id: journalSelectedId,
        tags: $("jd-tags").value,
        notes: $("jd-notes").value,
        favorite: $("jd-favorite").checked
      });
      showToast(lang === "es" ? "Viaje actualizado" : "Trip saved");
      loadJournal();
    };
    $("jd-delete").onclick = async () => {
      if (!journalSelectedId) return;
      await apiPost("/api/journal", { op: "remove", id: journalSelectedId });
      $("journal-detail").classList.add("hidden");
      loadJournal();
    };
    $("jd-restore").onclick = async () => {
      if (!journalSelectedId) return;
      await apiPost("/api/journal", { op: "restore", id: journalSelectedId });
      $("journal-detail").classList.add("hidden");
      loadJournal();
    };

    // Status Editor
    $("btn-reset-templates").onclick = () => action("resetTemplates");
    document.querySelectorAll("#editor-mode-group .seg-btn").forEach((b) => {
      b.onclick = () => action("switchDiscordProfile", { mode: b.dataset.mode });
    });
    document.querySelectorAll("#editor-dlang-group .seg-btn").forEach((b) => {
      b.onclick = async () => {
        await saveConfig({ discordLanguage: b.dataset.dlang });
        setTimeout(triggerPreview, 120);
      };
    });
    const edChecks = [
      ["ed-showCargo", "showCargo"], ["ed-showRoute", "showRoute"], ["ed-showCity", "showCity"],
      ["ed-showCountry", "showCountry"], ["ed-showDistance", "showDistance"],
      ["ed-activityImage", "activityImage"], ["ed-activityTimer", "activityTimer"],
      ["ed-sessionTimer", "sessionTimer"]
    ];
    edChecks.forEach(([id, key]) => {
      $(id).onchange = async () => {
        await saveConfig({ [key]: $(id).checked });
        triggerPreview();
      };
    });
    $("ed-useCustom").onchange = () => {
      $("ed-custom-body").classList.toggle("hidden", !$("ed-useCustom").checked);
      saveTemplatesFromEditor();
    };
    document.querySelectorAll("#ed-stage-tabs .seg-btn").forEach((b) => {
      b.onclick = () => {
        editorStage = Number(b.dataset.stage || "1");
        document.querySelectorAll("#ed-stage-tabs .seg-btn").forEach((x) => x.classList.toggle("active", x === b));
        syncEditorInputsFromState();
        triggerPreview();
      };
    });
    document.querySelectorAll("[data-preset]").forEach((b) => {
      b.onclick = async () => {
        const setIdx = Number(b.dataset.preset || "0");
        const pLang = state?.discordLanguage === "es" ? "es" : "en";
        const arr = (PRESETS[pLang] || PRESETS.en)[setIdx];
        $("ed-useCustom").checked = true;
        $("ed-custom-body").classList.remove("hidden");
        $("ed-line1").value = arr[editorStage].first;
        $("ed-line2").value = arr[editorStage].second;
        await saveConfig({ useCustomTemplates: true, phaseTemplates: arr });
        triggerPreview();
      };
    });
    ["ed-line1", "ed-line2"].forEach((id) => {
      $(id).onfocus = () => { focusedEditorInput = $(id); };
      $(id).oninput = saveTemplatesFromEditor;
    });

    // Settings subtabs
    document.querySelectorAll("#settings-subtabs .seg-btn").forEach((b) => {
      b.onclick = () => {
        const view = b.dataset.sview;
        document.querySelectorAll("#settings-subtabs .seg-btn").forEach((x) => x.classList.toggle("active", x === b));
        ["general", "privacy", "obs", "data"].forEach((sec) => {
          $(`set-sec-${sec}`).classList.toggle("hidden", sec !== view);
        });
        if (view === "data") loadDiagnostics();
      };
    });

    document.querySelectorAll("#set-miles .seg-btn").forEach((b) => {
      b.onclick = () => saveConfig({ miles: b.dataset.val === "true" });
    });
    document.querySelectorAll("#set-clock12 .seg-btn").forEach((b) => {
      b.onclick = () => saveConfig({ clock12: b.dataset.val === "true" });
    });
    const simpleSetChecks = [
      ["set-closeToTray", "closeToTray"], ["set-startsWithWindows", "startsWithWindows"],
      ["set-lowPower", "lowPower"], ["set-reduceMotion", "reduceMotion"],
      ["set-highContrast", "highContrast"], ["set-readerDisabled", "readerDisabled"],
      ["set-goal-deliveries", "goalDeliveries"], ["set-hideRoaming", "hideRoamingLocation"],
      ["set-hideDelivery", "hideDeliveryLocation"], ["set-pauseShortcut", "pauseShortcut"],
      ["set-freeDriveLog", "journalFreeDrive"], ["set-recognizeMap", "recognizeMap"],
      ["set-recognizePhoto", "recognizePhoto"], ["set-restNotice", "restNotice"],
      ["set-reconnectNotice", "reconnectNotice"], ["set-previewUpdates", "previewUpdates"]
    ];
    simpleSetChecks.forEach(([id, key]) => {
      $(id).onchange = () => saveConfig({ [key]: $(id).checked });
    });
    $("set-privacyShortcut").onchange = () => saveConfig({ privacyShortcut: Number($("set-privacyShortcut").value) });
    $("set-alertMode").onchange = () => saveConfig({ alertMode: $("set-alertMode").value });
    $("set-fuelThreshold").onchange = () => saveConfig({ fuelThreshold: Number($("set-fuelThreshold").value || "0") });
    $("set-monthly-goal").onchange = () => saveConfig({ monthlyGoal: Number($("set-monthly-goal").value || "0") });

    $("btn-locate-game").onclick = () => action("locateGame");
    $("btn-retry-setup").onclick = () => action("retryGameSetup");
    $("btn-open-plugins").onclick = () => action("openPluginFolder");
    $("set-driver-select").onchange = () => action("switchDriver", { name: $("set-driver-select").value });
    $("btn-driver-add").onclick = () => {
      const name = $("set-driver-new").value.trim();
      $("set-driver-new").value = "";
      action("switchDriver", { name });
    };

    const obsChanged = () => saveConfig({
      obs: {
        browser: $("obs-enable").checked,
        route: $("obs-route").checked,
        distance: $("obs-distance").checked,
        waiting: $("obs-waiting").value,
        position: $("obs-position").value,
        size: Number($("obs-size").value),
        font: Number($("obs-font").value),
        opacity: Number($("obs-opacity").value),
        radius: Number($("obs-radius").value)
      }
    });
    ["obs-enable", "obs-route", "obs-distance", "obs-waiting", "obs-position", "obs-size", "obs-font", "obs-opacity", "obs-radius"].forEach((id) => {
      $(id).onchange = obsChanged;
    });
    $("btn-obs-copy").onclick = async () => {
      const val = $("obs-url").value;
      if (!val) return;
      await navigator.clipboard.writeText(val);
      showToast(lang === "es" ? "URL copiada al portapapeles" : "OBS URL copied to clipboard");
    };
    $("btn-obs-rotate").onclick = () => action("rotateObsKey");

    $("btn-backup-now").onclick = () => action("backupNow", { includeRecordings: false });
    $("btn-restore-backup").onclick = () => action("restoreBackup");
    $("btn-open-data").onclick = () => action("openDataFolder");
    $("btn-toggle-portable").onclick = () => action("togglePortable", { copyData: true });
    $("btn-import-catalog").onclick = () => action("importCatalog");
    $("btn-reset-catalog").onclick = () => action("resetCatalog");
    $("btn-pick-backup-dir").onclick = () => action("pickBackupFolder");

    $("btn-check-updates").onclick = async () => {
      const res = await action("checkUpdates");
      showToast(res.available
        ? (lang === "es" ? `Actualización disponible: v${res.version}` : `Update available: v${res.version}`)
        : (lang === "es" ? "Tienes la última versión" : "You are on the latest version"));
    };
    $("btn-install-update").onclick = () => action("installUpdate");
    $("btn-check-reader").onclick = async () => {
      const res = await action("checkReaderVersion");
      if (res.ok) showToast(`RenCloud: bundled ${res.bundled} · latest ${res.latest}`);
    };
    $("btn-copy-diag").onclick = async () => {
      await loadDiagnostics();
      await navigator.clipboard.writeText($("diag-box").textContent);
      showToast(lang === "es" ? "Diagnóstico copiado" : "Diagnostics copied");
    };

    $("btn-about-github").onclick = () => action("openExternal", { url: "https://github.com/JesusCenMon/ETS2-Discord-Presence" });
    $("btn-about-releases").onclick = () => action("openExternal", { url: "https://github.com/JesusCenMon/ETS2-Discord-Presence/releases" });
    $("btn-about-data").onclick = () => action("openDataFolder");

    window.addEventListener("resize", () => {
      if (currentTab === "trip") drawLiveMap();
    });
  }

  function startSse() {
    const es = new EventSource(`/api/events?token=${encodeURIComponent(TOKEN)}`);
    es.onmessage = (ev) => {
      try { updateState(JSON.parse(ev.data)); } catch { }
    };
    es.onerror = () => {
      setTimeout(() => { apiGet("/api/state").then(updateState).catch(() => { }); }, 1500);
    };
  }

  async function init() {
    wireEvents();
    applyTranslations();
    applyTheme("nordic", []);
    try {
      const initial = await apiGet("/api/state");
      updateState(initial);
    } catch { }
    startSse();
  }

  document.addEventListener("DOMContentLoaded", init);
})();
