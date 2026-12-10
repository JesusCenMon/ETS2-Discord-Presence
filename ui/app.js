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

  let editorView = "quick";
  let editorStage = 1;
  let previewTimer = null;
  let configTimer = null;

  let themeFilter = "all";

  const MAJOR_CITIES = new Set([
    "oslo", "bergen", "stockholm", "göteborg", "københavn", "helsinki", "tallinn", "riga", "vilnius",
    "berlin", "hamburg", "münchen", "frankfurt", "köln", "amsterdam", "rotterdam", "brussel", "paris",
    "lyon", "marseille", "london", "manchester", "edinburgh", "dublin", "madrid", "barcelona", "lisboa",
    "milano", "roma", "napoli", "zürich", "wien", "praha", "warszawa", "gdansk", "budapest", "bucuresti",
    "sofia", "beograd", "zagreb", "athens", "thessaloniki", "istanbul", "reykjavik"
  ]);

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
      "nav.quit": "Quit app",
      "top.tray": "Minimize to tray",
      "home.activeSession": "Current session",
      "home.cardHeading": "Discord Rich Presence",
      "home.editStatus": "Customize →",
      "home.controlsHeading": "Quick controls",
      "home.demoActive": "Demo preview active",
      "home.lastCompleted": "Completed delivery",
      "home.viewJournal": "Open journal",
      "home.summaryHeading": "Driver logbook",
      "home.openLogbook": "Journal →",
      "home.monthlyGoal": "Monthly target",
      "action.pauseShare": "Pause presence",
      "action.resumeShare": "Resume presence",
      "action.pause15": "15m",
      "action.pause60": "1h",
      "action.hideDest": "Hide destination",
      "action.discreet": "Discreet mode",
      "action.demo": "Try 1m demo",
      "action.stopDemo": "Stop demo",
      "demo.job": "Freight",
      "demo.roam": "Roam",
      "demo.coach": "Coach",
      "demo.paused": "Paused",
      "kpi.route": "Route",
      "kpi.cargo": "Cargo",
      "kpi.distance": "Remaining",
      "kpi.truck": "Vehicle",
      "stat.trips": "Trips",
      "stat.totalKm": "Total distance",
      "stat.weekKm": "This week",
      "stat.countries": "Countries",
      "trip.mapHeading": "Position & route",
      "trip.center": "Center",
      "trip.telEyebrow": "Route Advisor",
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
      "trip.activityEyebrow": "In-game activity",
      "screen.auto": "Auto",
      "screen.map": "Map",
      "screen.photo": "Photo",
      "screen.customize": "Garage",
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
      "analytics.daily": "Last 14 days",
      "analytics.topRoutes": "Top routes",
      "analytics.topCargoes": "Top cargoes",
      "analytics.countries": "Countries visited",
      "editor.heading": "Status Editor",
      "editor.tabQuick": "Quick mode",
      "editor.tabCustom": "Custom templates",
      "editor.reset": "Reset",
      "mode.normal": "Normal",
      "mode.stream": "Streamer",
      "mode.private": "Discreet",
      "editor.fieldsHeading": "Visible fields",
      "ed.cargo": "Cargo",
      "ed.route": "Origin → Destination",
      "ed.city": "Nearby city",
      "ed.country": "Country & flag",
      "ed.distance": "Remaining distance",
      "ed.artwork": "Cover image",
      "ed.timer": "Elapsed timer",
      "ed.sessionTimer": "Full session timer",
      "ed.enableCustom": "Enable custom text templates",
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
      "editor.previewHeading": "Discord Card",
      "ed.bytes1": "Top line length",
      "ed.bytes2": "Bottom line length",
      "ed.tip": "Empty variables separated by · are automatically omitted.",
      "themes.heading": "Themes",
      "themes.filterAll": "All",
      "themes.filterCached": "Ready offline",
      "themes.filterOnline": "Downloadable",
      "themes.sub": "Each theme updates the full ETS2 background, panel atmosphere, and accent color across the app.",
      "set.heading": "Settings",
      "set.tabGeneral": "General",
      "set.tabPrivacy": "Privacy & Alerts",
      "set.tabObs": "OBS Overlay",
      "set.tabData": "Data & Updates",
      "set.appEyebrow": "App behavior",
      "set.distanceUnit": "Units",
      "set.clockFormat": "Clock",
      "set.closeToTray": "Minimize to tray on close",
      "set.closeToTrayDesc": "Suspends UI while hidden so RAM/CPU stays low while driving.",
      "set.startup": "Start minimized with Windows",
      "set.lowPower": "Low-power polling while idle",
      "set.reduceMotion": "Reduce animations",
      "set.highContrast": "High contrast",
      "set.gameEyebrow": "ETS2 & driver",
      "set.gameFolder": "ETS2 folder",
      "set.pluginStatus": "Telemetry plugin",
      "set.locateGame": "Locate ETS2…",
      "set.retryPlugin": "Verify plugin",
      "set.openPlugins": "Plugins folder",
      "set.disableReader": "Pause ETS2 memory reader",
      "set.freeDriveLog": "Log free-driving sessions",
      "set.driverProfile": "Driver profile",
      "set.newDriverPh": "New driver…",
      "set.addDriver": "Switch / Add",
      "set.goalEyebrow": "Monthly target",
      "set.goalDeliveries": "Count deliveries",
      "set.privacyEyebrow": "Privacy & hotkeys",
      "set.hideRoaming": "Hide location in free roaming",
      "set.hideDelivery": "Hide route & city during deliveries",
      "set.pauseHotkey": "Pause hotkey (Ctrl + Alt + F11)",
      "set.destHotkey": "Hide destination hotkey",
      "opt.disabled": "Disabled",
      "set.alertsEyebrow": "Screens & alerts",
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
      "obs.eyebrow": "OBS Browser Source",
      "obs.enable": "Enable local OBS overlay",
      "obs.desc": "Runs on 127.0.0.1 and ignores paused or demo states.",
      "obs.url": "Overlay URL",
      "obs.copy": "Copy",
      "obs.rotate": "Rotate",
      "obs.showRoute": "Show route",
      "obs.showDist": "Show remaining distance",
      "obs.waiting": "Standby text",
      "obs.styleEyebrow": "Style",
      "obs.position": "Alignment",
      "obs.left": "Left",
      "obs.center": "Center",
      "obs.right": "Right",
      "obs.size": "Scale",
      "obs.font": "Font size",
      "obs.opacity": "Opacity",
      "obs.radius": "Corner radius",
      "data.eyebrow": "Backups & storage",
      "data.folder": "Data folder",
      "data.mode": "Mode",
      "data.lastBackup": "Last backup",
      "data.catalog": "City catalog",
      "data.backupNow": "Create backup…",
      "data.restore": "Restore…",
      "data.openFolder": "Open folder",
      "data.togglePortable": "Portable mode",
      "data.importCatalog": "Import city catalog…",
      "data.resetCatalog": "Reset catalog",
      "data.autoBackup": "Auto-backup folder",
      "data.chooseFolder": "Choose…",
      "diag.eyebrow": "Updates & diagnostics",
      "diag.previewChannel": "Include pre-release updates",
      "diag.checkUpdates": "Check updates",
      "diag.installUpdate": "Download & update",
      "diag.checkReader": "Check reader",
      "diag.copyReport": "Copy diagnostics",
      "faq.heading": "Frequently asked questions",
      "help.heading": "Help & troubleshooting",
      "about.eyebrow": "About ETS2 Discord Presence",
      "about.desc": "Lightweight Windows companion for Euro Truck Simulator 2. Reads live SCS Telemetry (freight deliveries, Coaches passenger routes, fuel, cities, countries, and trip analytics) directly on your device with zero manual Discord setup required.",
      "about.github": "GitHub repository",
      "about.releases": "View releases",
      "about.openData": "Open local data"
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
      "top.tray": "Minimizar a la bandeja",
      "home.activeSession": "Sesión actual",
      "home.cardHeading": "Discord Rich Presence",
      "home.editStatus": "Personalizar →",
      "home.controlsHeading": "Controles rápidos",
      "home.demoActive": "Vista demo activa",
      "home.lastCompleted": "Entrega completada",
      "home.viewJournal": "Abrir diario",
      "home.summaryHeading": "Bitácora del conductor",
      "home.openLogbook": "Diario →",
      "home.monthlyGoal": "Meta mensual",
      "action.pauseShare": "Pausar presencia",
      "action.resumeShare": "Reanudar presencia",
      "action.pause15": "15m",
      "action.pause60": "1h",
      "action.hideDest": "Ocultar destino",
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
      "stat.trips": "Viajes",
      "stat.totalKm": "Distancia total",
      "stat.weekKm": "Esta semana",
      "stat.countries": "Países",
      "trip.mapHeading": "Posición y ruta",
      "trip.center": "Centrar",
      "trip.telEyebrow": "Route Advisor",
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
      "trip.activityEyebrow": "Actividad en el juego",
      "screen.auto": "Auto",
      "screen.map": "Mapa",
      "screen.photo": "Foto",
      "screen.customize": "Taller",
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
      "analytics.daily": "Últimos 14 días",
      "analytics.topRoutes": "Rutas frecuentes",
      "analytics.topCargoes": "Cargas principales",
      "analytics.countries": "Países visitados",
      "editor.heading": "Editor de estado",
      "editor.tabQuick": "Modo rápido",
      "editor.tabCustom": "Plantillas personalizadas",
      "editor.reset": "Restablecer",
      "mode.normal": "Normal",
      "mode.stream": "Streamer",
      "mode.private": "Discreto",
      "editor.fieldsHeading": "Datos visibles",
      "ed.cargo": "Carga",
      "ed.route": "Origen → Destino",
      "ed.city": "Ciudad cercana",
      "ed.country": "País y bandera",
      "ed.distance": "Distancia restante",
      "ed.artwork": "Imagen de portada",
      "ed.timer": "Cronómetro",
      "ed.sessionTimer": "Contar sesión completa",
      "ed.enableCustom": "Activar plantillas de texto personalizadas",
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
      "editor.previewHeading": "Tarjeta de Discord",
      "ed.bytes1": "Longitud línea 1",
      "ed.bytes2": "Longitud línea 2",
      "ed.tip": "Las variables vacías separadas por · se ocultan automáticamente.",
      "themes.heading": "Temas",
      "themes.filterAll": "Todos",
      "themes.filterCached": "Listos offline",
      "themes.filterOnline": "Descargables",
      "themes.sub": "Cada tema cambia el fondo completo de ETS2, el tono de los paneles y el color de acento de toda la aplicación.",
      "set.heading": "Ajustes",
      "set.tabGeneral": "General",
      "set.tabPrivacy": "Privacidad y avisos",
      "set.tabObs": "Overlay OBS",
      "set.tabData": "Datos y versión",
      "set.appEyebrow": "Comportamiento",
      "set.distanceUnit": "Unidades",
      "set.clockFormat": "Reloj",
      "set.closeToTray": "Minimizar a la bandeja al cerrar",
      "set.closeToTrayDesc": "Suspende la interfaz al ocultarse para reducir consumo al conducir.",
      "set.startup": "Iniciar minimizado con Windows",
      "set.lowPower": "Bajo consumo al estar inactivo",
      "set.reduceMotion": "Reducir animaciones",
      "set.highContrast": "Alto contraste",
      "set.gameEyebrow": "ETS2 y conductor",
      "set.gameFolder": "Carpeta de ETS2",
      "set.pluginStatus": "Plugin de telemetría",
      "set.locateGame": "Localizar ETS2…",
      "set.retryPlugin": "Verificar plugin",
      "set.openPlugins": "Carpeta plugins",
      "set.disableReader": "Pausar lector de memoria",
      "set.freeDriveLog": "Guardar conducción libre",
      "set.driverProfile": "Perfil de conductor",
      "set.newDriverPh": "Nuevo perfil…",
      "set.addDriver": "Cambiar / Añadir",
      "set.goalEyebrow": "Meta mensual",
      "set.goalDeliveries": "Contar entregas",
      "set.privacyEyebrow": "Privacidad y atajos",
      "set.hideRoaming": "Ocultar ubicación en conducción libre",
      "set.hideDelivery": "Ocultar ruta y ciudad en entregas",
      "set.pauseHotkey": "Atajo de pausa (Ctrl + Alt + F11)",
      "set.destHotkey": "Atajo para ocultar destino",
      "opt.disabled": "Desactivado",
      "set.alertsEyebrow": "Pantallas y avisos",
      "set.recognizeMap": "Detectar mapa del mundo",
      "set.ocrNote": "Usa el OCR local de Windows; no envía imágenes a internet.",
      "set.recognizePhoto": "Detectar modo foto",
      "set.restNotice": "Aviso de descanso",
      "set.reconnectNotice": "Aviso al reconectar Discord",
      "set.fuelThreshold": "Aviso de combustible bajo (%, 0 = desactivado)",
      "set.alertMode": "Silenciar avisos",
      "opt.never": "Nunca",
      "opt.duringJobs": "En entrega",
      "opt.always": "Siempre",
      "obs.eyebrow": "Fuente de navegador OBS",
      "obs.enable": "Activar overlay local para OBS",
      "obs.desc": "Funciona en 127.0.0.1 e ignora estados en pausa o demo.",
      "obs.url": "URL del overlay",
      "obs.copy": "Copiar",
      "obs.rotate": "Renovar",
      "obs.showRoute": "Mostrar ruta",
      "obs.showDist": "Mostrar distancia restante",
      "obs.waiting": "Texto en espera",
      "obs.styleEyebrow": "Estilo",
      "obs.position": "Alineación",
      "obs.left": "Izquierda",
      "obs.center": "Centro",
      "obs.right": "Derecha",
      "obs.size": "Escala",
      "obs.font": "Tamaño de letra",
      "obs.opacity": "Opacidad",
      "obs.radius": "Radio de esquinas",
      "data.eyebrow": "Copias y datos",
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
      "data.autoBackup": "Carpeta de copia automática",
      "data.chooseFolder": "Elegir…",
      "diag.eyebrow": "Actualizaciones y diagnóstico",
      "diag.previewChannel": "Incluir versiones preliminares",
      "diag.checkUpdates": "Buscar actualización",
      "diag.installUpdate": "Descargar y actualizar",
      "diag.checkReader": "Comprobar lector",
      "diag.copyReport": "Copiar diagnóstico",
      "faq.heading": "Preguntas frecuentes",
      "help.heading": "Ayuda y solución de problemas",
      "about.eyebrow": "Acerca de ETS2 Discord Presence",
      "about.desc": "Cliente ligero de escritorio para Euro Truck Simulator 2. Lee telemetría SCS en vivo (entregas, rutas de autocares Coaches, combustible, ciudades, países y estadísticas de viaje) de forma 100 % local y se conecta automáticamente a Discord.",
      "about.github": "Repositorio en GitHub",
      "about.releases": "Ver versiones",
      "about.openData": "Abrir datos locales"
    }
  };

  const FAQ_ITEMS = {
    en: [
      { q: "How does automatic Discord connection work?", a: "ETS2 Discord Presence ships with its public Application ID built in. Keep the Discord desktop app running and your Rich Presence connects automatically over local IPC — no Developer Portal setup needed." },
      { q: "How do Themes work?", a: "Nordic Horizons is bundled offline inside the .exe. Selecting any other official ETS2 theme caches its 16:9 artwork locally and updates the background, panel tone, and accent color across the entire app." },
      { q: "Does any gameplay data leave my PC?", a: "Never. SCS shared memory is read strictly locally, trip logs live in local JSON files, and optional World Map / Photo Mode detection uses offline Windows OCR." },
      { q: "What happens when I close the window?", a: "Closing minimizes cleanly to the Windows system tray and suspends WebView2 so background CPU and RAM remain minimal while driving. Click the power icon in the top bar to exit completely." }
    ],
    es: [
      { q: "¿Cómo se conecta automáticamente a Discord?", a: "ETS2 Discord Presence trae integrado su Application ID público. Solo mantén Discord de escritorio abierto y tu estado se conecta por IPC local sin configurar nada manual." },
      { q: "¿Cómo funcionan los Temas?", a: "Nordic Horizons viene integrado offline dentro del .exe. Al elegir cualquier otro tema oficial de ETS2 su carátula 16:9 se cachea en tu equipo y cambia el fondo, el tono de los paneles y el acento de toda la app." },
      { q: "¿Se envían mis datos de viaje o capturas a internet?", a: "Nunca. Toda la telemetría se lee en memoria local, el diario se guarda en JSON local y el detector opcional de mapa o modo foto usa el OCR offline de Windows." },
      { q: "¿Qué pasa al cerrar la ventana?", a: "Se oculta a la bandeja del sistema y suspende WebView2 para no gastar recursos mientras conduces. Usa el botón de salir en la barra superior para cerrar por completo." }
    ]
  };

  const HELP_CARDS = {
    en: [
      { t: "ETS2 running but status stays on Standby", p: "Open Settings → General and click Verify plugin, then restart ETS2 so scs-telemetry loads inside the game." },
      { t: "Discord shows nothing when connected", p: "Open Discord Settings → Activity Privacy and enable 'Share my detected activity with others'. Use Try 1m demo on Home to test immediately." },
      { t: "Map / Photo detection", p: "Use Borderless Windowed mode in ETS2 and ensure a Windows OCR language pack is installed in Windows Settings." },
      { t: "Global Hotkeys", p: "Alt+1..5 switches tabs inside the app; Ctrl+Alt+F7/F8/F9 hides your destination globally; Ctrl+Alt+F11 pauses or resumes Discord presence." }
    ],
    es: [
      { t: "ETS2 está abierto pero aparece en espera", p: "Abre Ajustes → General y pulsa Verificar plugin; luego reinicia ETS2 para que el juego cargue scs-telemetry." },
      { t: "Discord conectado pero sin tarjeta", p: "En Discord → Ajustes → Privacidad de actividad, activa compartir tu actividad detectada. Prueba Demo 1m en Inicio." },
      { t: "Detección de Mapa / Modo foto", p: "Usa ETS2 en Ventana sin bordes y verifica que Windows tenga un idioma OCR instalado." },
      { t: "Atajos de teclado", p: "Alt+1..5 cambia de pestaña; Ctrl+Alt+F7/F8/F9 oculta el destino globalmente; Ctrl+Alt+F11 pausa o reanuda Discord." }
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

  function setValueWithUnit(el, value, unit) {
    if (!el) return;
    el.replaceChildren();
    el.append(document.createTextNode(String(value)));
    if (unit) {
      const span = document.createElement("span");
      span.className = "unit";
      span.textContent = unit;
      el.append(span);
    }
  }

  function setDistHtml(el, km, digits = 0) {
    if (km === null || km === undefined || Number.isNaN(km)) {
      el.textContent = "—";
      return;
    }
    const miles = state?.settings?.miles;
    const v = miles ? km / 1.609344 : km;
    setValueWithUnit(el, v.toFixed(digits), miles ? "mi" : "km");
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
    setTimeout(() => el.remove(), 3000);
  }

  function hexToRgba(hex, alpha) {
    const clean = (hex || "#eab338").replace("#", "");
    const n = parseInt(clean.length === 3 ? clean.replace(/(.)/g, "$1$1") : clean, 16);
    if (Number.isNaN(n)) return `rgba(234, 179, 56, ${alpha})`;
    return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${alpha})`;
  }

  function applyTheme(themeId, themes) {
    const found = (themes || []).find((th) => th.id === themeId) || (themes || [])[0];
    if (found) {
      document.documentElement.style.setProperty("--accent", found.accent);
      document.documentElement.style.setProperty("--warm", found.warm);
      document.documentElement.style.setProperty("--accent-soft", hexToRgba(found.accent, 0.15));
      if (found.tintRgb) {
        document.documentElement.style.setProperty("--tint-rgb", found.tintRgb);
      }
    }
    const targetId = found ? found.id : (themeId || "nordic");
    if (lastThemeId === targetId) return;
    const isInitial = lastThemeId === null;
    lastThemeId = targetId;
    const url = withToken(`/api/theme-art/${encodeURIComponent(targetId)}`);
    const img = new Image();
    img.onload = () => {
      const fade = $("backdrop-fade");
      const base = $("backdrop");
      if (isInitial) {
        base.style.backgroundImage = `url("${url}")`;
        fade.style.opacity = "0";
        return;
      }
      fade.style.backgroundImage = `url("${url}")`;
      fade.style.opacity = "1";
      setTimeout(() => {
        base.style.backgroundImage = `url("${url}")`;
        fade.style.opacity = "0";
      }, 280);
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
    $("btn-lang-toggle").textContent = lang.toUpperCase();
    $("btn-tray").title = t("top.tray");
    $("btn-quit").title = t("nav.quit");
    document.querySelectorAll(".nav-util").forEach((btn) => {
      const lbl = t(`nav.${btn.dataset.tab}`);
      btn.title = lbl;
      btn.setAttribute("aria-label", lbl);
    });
    renderStaticHelp();
    renderTokenChips();
  }

  function renderStaticHelp() {
    const faqHost = $("faq-list");
    faqHost.replaceChildren();
    (FAQ_ITEMS[lang] || FAQ_ITEMS.en).forEach((item) => {
      const box = document.createElement("div");
      box.className = "doc-item";
      const q = document.createElement("div");
      q.className = "doc-q";
      q.textContent = item.q;
      const a = document.createElement("div");
      a.className = "doc-a";
      a.textContent = item.a;
      box.append(q, a);
      faqHost.appendChild(box);
    });

    const helpHost = $("help-grid");
    helpHost.replaceChildren();
    (HELP_CARDS[lang] || HELP_CARDS.en).forEach((c) => {
      const card = document.createElement("div");
      card.className = "doc-card";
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
      card.className = "doc-card";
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
    document.body.dataset.view = tab;
    document.querySelectorAll(".nav-tab, .nav-util").forEach((b) => {
      b.classList.toggle("active", b.dataset.tab === tab);
    });
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.toggle("active", p.id === `tab-${tab}`));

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

    $("brand-version").textContent = `v${next.version || "1.2.0"}`;
    $("about-version").textContent = `v${next.version || "1.2.0"} · Automatic Discord Presence · Local-only telemetry`;
    $("about-logo-img").src = withToken("/api/discord-art/logo.png");

    applyTheme(next.settings.dlcTheme, next.themes);

    if (next.runtime.toast && next.runtime.toast.seq > lastToastSeq) {
      lastToastSeq = next.runtime.toast.seq;
      showToast(next.runtime.toast.message);
    }

    renderAlertBanner(next);
    renderTopStatus(next);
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
      btn.className = "btn btn-primary btn-xs";
      btn.textContent = btnLabel;
      btn.onclick = onClick;
      actions.appendChild(btn);
    }
    banner.classList.remove("hidden");
  }

  function renderTopStatus(s) {
    const dot = $("mini-dot");
    dot.className = "led " + (s.discord.status === "connected" ? "ok" : s.discord.status === "reconnecting" ? "warn" : "");
    $("mini-title").textContent = s.telemetry
      ? (s.telemetry.onJob ? `${s.telemetry.origin || "?"} → ${s.telemetry.destination || "?"}` : (s.telemetry.countryName || s.runtime.gamePhaseLabel))
      : `ETS2 · ${s.runtime.gamePhaseLabel}`;
    $("mini-sub").textContent = `Discord ${s.discord.statusLabel.toLowerCase()}`;
  }

  function renderHome(s) {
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

    const appName = s.presence.activityName || "Euro Truck Simulator 2";
    $("home-card-app").textContent = lang === "es" ? `Jugando a ${appName}` : `Playing ${appName}`;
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

    const shareBtn = $("btn-toggle-share");
    shareBtn.textContent = s.runtime.paused ? t("action.resumeShare") : t("action.pauseShare");

    $("chk-private-dest").checked = !!s.runtime.privateDestination;
    $("chk-discreet").checked = !!s.runtime.discreet;

    const demoBtn = $("btn-demo");
    demoBtn.textContent = s.runtime.demoActive ? t("action.stopDemo") : t("action.demo");
    demoBtn.classList.toggle("is-on", s.runtime.demoActive);

    $("demo-bar").classList.toggle("hidden", !s.runtime.demoActive);
    document.querySelectorAll("#demo-scenarios .subtab").forEach((b) => {
      b.classList.toggle("active", b.dataset.demo === s.runtime.demoScenario);
    });

    $("home-kpi-route").textContent = tel?.onJob ? `${tel.origin || "—"} → ${tel.destination || "—"}` : (tel?.countryName || "—");
    $("home-kpi-cargo").textContent = tel?.onJob ? (tel.coach ? (lang === "es" ? "Pasajeros" : "Passengers") : (tel.cargo || "—")) : "—";
    setDistHtml($("home-kpi-distance"), tel?.remainingKm, 0);
    $("home-kpi-truck").textContent = tel?.truck || "—";

    const comp = s.summary.completedTrip;
    if (comp) {
      $("home-finished-line").textContent = `${comp.origin || "?"} → ${comp.destination || "?"} · ${fmtDist(comp.km)} · ${comp.cargo || t("journal.free")}`;
      $("home-finished-banner").classList.remove("hidden");
    } else {
      $("home-finished-banner").classList.add("hidden");
    }

    const activeTheme = (s.themes || []).find((th) => th.id === s.settings.dlcTheme);
    const themeTitle = activeTheme ? (lang === "es" ? activeTheme.nameEs : activeTheme.nameEn) : "Nordic Horizons";
    $("sys-theme-name").textContent = themeTitle;
    $("themes-active-pill").textContent = themeTitle;

    $("stat-total-trips").textContent = String(s.summary.totalTrips);
    setDistHtml($("stat-total-km"), s.summary.totalKm, 0);
    setDistHtml($("stat-week-km"), s.summary.weekKm, 0);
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
    $("trip-screen-hint").title = s.runtime.screenDiagnostic || "";
    document.querySelectorAll("#game-screen-group .subtab").forEach((b) => {
      b.classList.toggle("active", (b.dataset.screen || "") === (s.runtime.selectedGameScreen || ""));
    });

    const fuelEl = $("trip-val-fuel");
    const restEl = $("trip-val-rest");
    fuelEl.classList.remove("warn-text", "danger-text");
    restEl.classList.remove("warn-text", "danger-text");

    if (!tel) {
      $("trip-status-title").textContent = t("trip.waiting");
      $("trip-origin-city").textContent = "—";
      $("trip-dest-city").textContent = "—";
      $("trip-progress-bar").style.width = "0%";
      $("trip-progress-pct").textContent = "0%";
      $("trip-remaining-pill").textContent = "—";
      $("trip-eta-label").textContent = "ETA —";
      $("trip-val-cargo").textContent = "—";
      $("trip-val-remaining").textContent = "—";
      $("trip-val-planned").textContent = "—";
      $("trip-val-speed").textContent = "—";
      $("trip-val-location").textContent = "—";
      $("trip-val-truck").textContent = "—";
      fuelEl.textContent = "—";
      restEl.textContent = "—";
      $("trip-val-revenue").textContent = "—";
    } else {
      $("trip-status-title").textContent = s.runtime.gamePhaseLabel;
      $("trip-origin-city").textContent = tel.origin || (lang === "es" ? "Posición actual" : "Current position");
      $("trip-dest-city").textContent = tel.destination || "—";
      const pct = tel.progress != null ? tel.progress : 0;
      $("trip-progress-bar").style.width = `${pct}%`;
      $("trip-progress-pct").textContent = `${pct}%`;
      $("trip-remaining-pill").textContent = tel.remainingKm != null ? fmtDist(tel.remainingKm, 0) : "—";
      $("trip-eta-label").textContent = tel.arrivalTime ? `ETA ${tel.arrivalTime}` : "ETA —";
      $("trip-val-cargo").textContent = tel.coach ? (lang === "es" ? "Pasajeros" : "Passengers") : (tel.cargo || "—");
      setDistHtml($("trip-val-remaining"), tel.remainingKm, 1);
      setDistHtml($("trip-val-planned"), tel.plannedKm || null, 0);
      if (tel.speedKph != null) {
        const spd = s.settings.miles ? Math.round(tel.speedKph / 1.609344) : tel.speedKph;
        setValueWithUnit($("trip-val-speed"), spd, s.settings.miles ? "mph" : "km/h");
      } else {
        $("trip-val-speed").textContent = "—";
      }
      $("trip-val-location").textContent = [tel.city, tel.countryName].filter(Boolean).join(" · ") || "—";
      $("trip-val-truck").textContent = tel.truck || "—";

      if (tel.fuelPercent != null) {
        setValueWithUnit(fuelEl, `${tel.fuelPercent}%`, tel.fuelLitres != null ? `(${tel.fuelLitres} L)` : "");
        const thr = s.settings.fuelThreshold || 15;
        if (tel.fuelPercent <= Math.max(8, Math.floor(thr * 0.55))) fuelEl.classList.add("danger-text");
        else if (tel.fuelPercent <= thr) fuelEl.classList.add("warn-text");
      } else {
        fuelEl.textContent = "—";
      }

      if (tel.restMinutes != null) {
        restEl.textContent = fmtDur(tel.restMinutes * 60);
        if (tel.restMinutes <= 45) restEl.classList.add("danger-text");
        else if (tel.restMinutes <= 120) restEl.classList.add("warn-text");
      } else {
        restEl.textContent = "—";
      }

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

    ctx.fillStyle = "#0d1016";
    ctx.fillRect(0, 0, w, h);

    const scale = 0.0055 * mapCam.zoom;
    const toScreen = (x, z) => [w / 2 + (x - mapCam.cx) * scale, h / 2 + (z - mapCam.cz) * scale];

    // Subtle fine coordinate grid
    const gridStep = 20000;
    const startX = Math.floor((mapCam.cx - (w / 2) / scale) / gridStep) * gridStep;
    const endX = mapCam.cx + (w / 2) / scale;
    const startZ = Math.floor((mapCam.cz - (h / 2) / scale) / gridStep) * gridStep;
    const endZ = mapCam.cz + (h / 2) / scale;
    ctx.strokeStyle = "rgba(255,255,255,0.028)";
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

    ctx.textBaseline = "middle";
    const labels = [];
    for (const c of cities) {
      const [name, cx, cz] = c;
      const lower = name.toLowerCase();
      if (tel && tel.onJob) {
        if (!origPos && lower === (tel.origin || "").toLowerCase()) origPos = [cx, cz];
        if (!destPos && lower === (tel.destination || "").toLowerCase()) destPos = [cx, cz];
      }
      const [sx, sy] = toScreen(cx, cz);
      if (sx < -40 || sx > w + 40 || sy < -20 || sy > h + 20) continue;

      const prio = !!(tel && (name === tel.city || name === tel.origin || name === tel.destination));
      const major = MAJOR_CITIES.has(lower);
      ctx.fillStyle = prio ? "rgba(255, 255, 255, 0.85)" : major ? "rgba(195, 208, 228, 0.45)" : "rgba(155, 168, 190, 0.22)";
      ctx.beginPath();
      ctx.arc(sx, sy, prio ? 2.8 : major ? 2.1 : 1.4, 0, Math.PI * 2);
      ctx.fill();

      if (prio || major || mapCam.zoom >= 1.1) {
        labels.push({ name, sx, sy, rank: prio ? 2 : major ? 1 : 0 });
      }
    }
    labels.sort((a, b) => b.rank - a.rank);
    const placed = [];
    for (const lbl of labels) {
      ctx.font = lbl.rank === 2
        ? "600 11.5px 'Segoe UI', sans-serif"
        : lbl.rank === 1
          ? "500 11px 'Segoe UI', sans-serif"
          : "400 10px 'Segoe UI', sans-serif";
      const tw = ctx.measureText(lbl.name).width + 12;
      const th = 16;
      const lx = lbl.sx + 6;
      const ly = lbl.sy - th / 2;
      if (lbl.rank < 2 && placed.some((b) => !(lx + tw < b.x || lx > b.x + b.w || ly + th < b.y || ly > b.y + b.h))) continue;
      placed.push({ x: lx, y: ly, w: tw, h: th });
      ctx.fillStyle = lbl.rank === 2 ? "#ffffff" : lbl.rank === 1 ? "rgba(218, 226, 238, 0.76)" : "rgba(165, 176, 194, 0.48)";
      ctx.fillText(lbl.name, lbl.sx + 6, lbl.sy);
    }

    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#eab338";
    const warm = getComputedStyle(document.documentElement).getPropertyValue("--warm").trim() || "#6cb4f0";

    if (tel && tel.onJob && destPos) {
      const [dx, dy] = toScreen(destPos[0], destPos[1]);
      const [tx, ty] = toScreen(tel.x, tel.z);
      ctx.save();
      ctx.setLineDash([4, 4]);
      ctx.strokeStyle = hexToRgba(warm, 0.72);
      ctx.lineWidth = 1.6;
      ctx.beginPath();
      ctx.moveTo(tx, ty);
      ctx.lineTo(dx, dy);
      ctx.stroke();
      ctx.restore();

      ctx.fillStyle = warm;
      ctx.beginPath();
      ctx.arc(dx, dy, 4.5, 0, Math.PI * 2);
      ctx.fill();
    }

    if (tel) {
      const [tx, ty] = toScreen(tel.x, tel.z);
      ctx.fillStyle = hexToRgba(accent, 0.24);
      ctx.beginPath();
      ctx.arc(tx, ty, 11, 0, Math.PI * 2);
      ctx.fill();
      ctx.fillStyle = accent;
      ctx.beginPath();
      ctx.arc(tx, ty, 4.5, 0, Math.PI * 2);
      ctx.fill();
      ctx.strokeStyle = "#0d1016";
      ctx.lineWidth = 1.4;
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
      tdFav.style.color = "var(--accent)";

      const tdRoute = document.createElement("td");
      tdRoute.textContent = e.origin && e.destination ? `${e.origin} → ${e.destination}` : (e.origin || t("journal.free"));

      const tdCargo = document.createElement("td");
      const tag = document.createElement("span");
      tag.className = "type-tag";
      tag.textContent = e.journeyType === "coach" ? t("demo.coach") : e.cargo ? t("demo.job") : t("demo.roam");
      tdCargo.append(tag, document.createTextNode(e.journeyType === "coach" ? t("journal.coaches") : (e.cargo || t("journal.free"))));

      const tdKm = document.createElement("td");
      tdKm.className = "num";
      setDistHtml(tdKm, e.km, 1);

      const tdDur = document.createElement("td");
      tdDur.className = "num";
      tdDur.textContent = fmtDur(e.drivingSeconds);

      const tdRes = document.createElement("td");
      const badge = document.createElement("span");
      badge.className = "res-badge " + (e.result === "delivered" ? "ok" : e.result === "cancelled" ? "cancel" : "end");
      badge.textContent = e.result === "delivered" ? t("journal.delivered") : e.result === "cancelled" ? t("journal.cancelled") : t("journal.ended");
      tdRes.appendChild(badge);

      const tdDate = document.createElement("td");
      tdDate.className = "num small muted";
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
    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#eab338";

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
        const b = document.createElement("span"); b.className = "num"; b.textContent = valFn(item);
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
    document.querySelectorAll("#editor-mode-group .subtab").forEach((b) => b.classList.toggle("active", b.dataset.mode === s.discordMode));
    document.querySelectorAll("#editor-dlang-group .subtab").forEach((b) => b.classList.toggle("active", b.dataset.dlang === state.discordLanguage));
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
    document.querySelectorAll("#editor-mode-group .subtab").forEach((b) => b.classList.toggle("active", b.dataset.mode === s.settings.discordMode));
    document.querySelectorAll("#editor-dlang-group .subtab").forEach((b) => b.classList.toggle("active", b.dataset.dlang === s.discordLanguage));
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
    const list = (s.themes || []).filter((th) => {
      if (themeFilter === "cached") return !!(th.isDefault || th.cached);
      if (themeFilter === "online") return !(th.isDefault || th.cached);
      return true;
    });
    const activeId = s.settings.dlcTheme;

    list.forEach((th) => {
      const card = document.createElement("button");
      card.type = "button";
      card.className = "theme-card" + (th.id === activeId ? " active" : "");
      card.onclick = async () => {
        applyTheme(th.id, s.themes || []);
        await saveConfig({ dlcTheme: th.id });
        showToast((lang === "es" ? th.nameEs : th.nameEn) + (lang === "es" ? " aplicado" : " applied"));
      };

      const thumb = document.createElement("div");
      thumb.className = "theme-thumb";
      const img = document.createElement("img");
      img.alt = th.nameEn;
      img.src = withToken(`/api/theme-art/${encodeURIComponent(th.id)}`);
      const badge = document.createElement("span");
      badge.className = "theme-badge";
      badge.textContent = th.badge;
      thumb.append(img, badge);

      if (th.id === activeId) {
        const check = document.createElement("span");
        check.className = "theme-active-check";
        check.innerHTML = `<svg viewBox="0 0 16 16" width="12" height="12" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M3.5 8.5L6.5 11.5L12.5 5"/></svg>`;
        thumb.appendChild(check);
      }

      const body = document.createElement("div");
      body.className = "theme-body";

      const headLine = document.createElement("div");
      headLine.className = "theme-head-line";
      const tName = document.createElement("div");
      tName.className = "theme-name";
      tName.textContent = lang === "es" ? th.nameEs : th.nameEn;

      const statusDot = document.createElement("span");
      const ready = !!(th.isDefault || th.cached);
      statusDot.className = "theme-dot " + (ready ? "ready" : "online");
      statusDot.title = ready
        ? (lang === "es" ? "Disponible sin conexión" : "Ready offline")
        : (lang === "es" ? "Se descarga y guarda al aplicar" : "Downloads & caches on select");
      headLine.append(tName, statusDot);

      const metaRow = document.createElement("div");
      metaRow.className = "theme-meta-row";
      const swatch = document.createElement("span");
      swatch.className = "theme-dot";
      swatch.style.background = th.accent;
      const tTag = document.createElement("span");
      tTag.textContent = lang === "es" ? th.tagEs : th.tagEn;
      metaRow.append(swatch, tTag);

      const tDesc = document.createElement("div");
      tDesc.className = "theme-desc";
      tDesc.textContent = lang === "es" ? th.descEs : th.descEn;

      body.append(headLine, metaRow, tDesc);
      card.append(thumb, body);
      grid.appendChild(card);
    });
  }

  // SETTINGS & DIAGNOSTICS
  function syncSettingsFromState(s) {
    const st = s.settings;
    const rt = s.runtime;
    document.querySelectorAll("#set-miles .subtab").forEach((b) => b.classList.toggle("active", b.dataset.val === String(!!st.miles)));
    document.querySelectorAll("#set-clock12 .subtab").forEach((b) => b.classList.toggle("active", b.dataset.val === String(!!st.clock12)));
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
    $("brand-home-btn").onclick = () => switchTab("home");
    document.querySelectorAll(".nav-tab, .nav-util").forEach((btn) => {
      btn.onclick = () => switchTab(btn.dataset.tab);
    });
    window.addEventListener("keydown", (ev) => {
      if (!ev.altKey || ev.ctrlKey || ev.metaKey) return;
      const map = { "1": "home", "2": "trip", "3": "journal", "4": "editor", "5": "themes" };
      if (map[ev.key]) { ev.preventDefault(); switchTab(map[ev.key]); }
    });

    $("mini-status-btn").onclick = () => switchTab(state?.telemetry ? "trip" : "home");
    $("hero-route-plate").onclick = () => switchTab("trip");
    $("sys-theme").onclick = () => switchTab("themes");
    $("home-discord-card").onclick = () => switchTab("editor");
    $("btn-home-edit-status").onclick = () => switchTab("editor");
    $("home-logbook-card").onclick = () => switchTab("journal");
    $("btn-home-open-logbook").onclick = () => switchTab("journal");
    $("btn-open-journal-from-home").onclick = () => switchTab("journal");

    $("btn-quit").onclick = () => action("quit");
    $("btn-tray").onclick = () => action("hideToTray");
    $("btn-lang-toggle").onclick = async () => {
      lang = lang === "en" ? "es" : "en";
      applyTranslations();
      if (state) updateState({ ...state, language: lang });
      await saveConfig({ language: lang });
    };

    $("btn-toggle-share").onclick = () => action("toggleSharing");
    $("btn-pause-15").onclick = () => action("pause15");
    $("btn-pause-60").onclick = () => action("pause60");
    $("chk-private-dest").onchange = () => action("togglePrivateDestination");
    $("chk-discreet").onchange = () => action("toggleDiscreet");
    $("btn-demo").onclick = () => action("toggleDemo", { scenario: state?.runtime?.demoScenario || "job" });
    $("btn-stop-demo-bar").onclick = () => action("toggleDemo", { scenario: state?.runtime?.demoScenario || "job" });
    document.querySelectorAll("#demo-scenarios .subtab").forEach((btn) => {
      btn.onclick = () => action("setDemoScenario", { scenario: btn.dataset.demo });
    });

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

    document.querySelectorAll("#game-screen-group .subtab").forEach((b) => {
      b.onclick = () => action("setGameScreen", { screen: b.dataset.screen || "" });
    });

    // Journal
    document.querySelectorAll("[data-jview]").forEach((b) => {
      b.onclick = () => {
        journalView = b.dataset.jview;
        journalPage = 1;
        document.querySelectorAll("[data-jview]").forEach((x) => x.classList.toggle("active", x === b));
        $("journal-toolbar").classList.toggle("hidden", journalView === "analytics");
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
    document.querySelectorAll("#editor-view-tabs .subtab").forEach((b) => {
      b.onclick = () => {
        editorView = b.dataset.eview;
        document.querySelectorAll("#editor-view-tabs .subtab").forEach((x) => x.classList.toggle("active", x === b));
        $("ed-view-quick").classList.toggle("hidden", editorView !== "quick");
        $("ed-view-custom").classList.toggle("hidden", editorView !== "custom");
      };
    });
    $("btn-reset-templates").onclick = () => action("resetTemplates");
    document.querySelectorAll("#editor-mode-group .subtab").forEach((b) => {
      b.onclick = () => action("switchDiscordProfile", { mode: b.dataset.mode });
    });
    document.querySelectorAll("#editor-dlang-group .subtab").forEach((b) => {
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
    document.querySelectorAll("#ed-stage-tabs .subtab").forEach((b) => {
      b.onclick = () => {
        editorStage = Number(b.dataset.stage || "1");
        document.querySelectorAll("#ed-stage-tabs .subtab").forEach((x) => x.classList.toggle("active", x === b));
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

    // Themes filter
    document.querySelectorAll("#theme-filter-tabs .subtab").forEach((b) => {
      b.onclick = () => {
        themeFilter = b.dataset.tfilter || "all";
        document.querySelectorAll("#theme-filter-tabs .subtab").forEach((x) => x.classList.toggle("active", x === b));
        if (state) renderThemes(state);
      };
    });

    // Settings subtabs
    document.querySelectorAll("#settings-subtabs .subtab").forEach((b) => {
      b.onclick = () => {
        const view = b.dataset.sview;
        document.querySelectorAll("#settings-subtabs .subtab").forEach((x) => x.classList.toggle("active", x === b));
        ["general", "privacy", "obs", "data"].forEach((sec) => {
          $(`set-sec-${sec}`).classList.toggle("hidden", sec !== view);
        });
        if (view === "data") loadDiagnostics();
      };
    });

    document.querySelectorAll("#set-miles .subtab").forEach((b) => {
      b.onclick = () => saveConfig({ miles: b.dataset.val === "true" });
    });
    document.querySelectorAll("#set-clock12 .subtab").forEach((b) => {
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
    try {
      const initial = await apiGet("/api/state");
      updateState(initial);
    } catch {
      applyTheme("nordic", []);
    }
    startSse();
  }

  document.addEventListener("DOMContentLoaded", init);
})();
