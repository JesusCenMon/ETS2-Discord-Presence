(() => {
  "use strict";

  const TOKEN = document.querySelector('meta[name="ets2-token"]')?.getAttribute("content") || window.__ETS2_TOKEN__ || "";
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
  let journalItemsMap = new Map();
  let journalSearchTimer = null;

  let replayView = "active";
  let replayList = { active: [], trashed: [] };
  let replayActiveFile = null;
  let replayActiveTrashed = false;
  let replayData = null;
  let replayPosMs = 0;
  let replayPlaying = false;
  let replayLastTick = 0;
  let replayRaf = 0;

  let editorStage = 1;
  let previewTimer = null;
  let configTimer = null;

  const I18N = {
    en: {
      "nav.home": "Home",
      "nav.trip": "Live Trip",
      "nav.journal": "Trip Journal",
      "nav.replays": "Replays",
      "nav.editor": "Status Editor",
      "nav.themes": "DLC Themes",
      "nav.settings": "Settings",
      "nav.faq": "FAQ",
      "nav.help": "Help",
      "nav.about": "About",
      "nav.quit": "Quit App",
      "top.tray": "Hide to Tray",
      "home.eyebrow": "DISCORD RICH PRESENCE",
      "home.cardHeading": "Live Presence Preview",
      "home.demoScenario": "Demo scenario:",
      "home.lastCompleted": "COMPLETED TRIP",
      "home.viewJournal": "Open Journal",
      "home.systemEyebrow": "STATUS & STATS",
      "home.summaryHeading": "Connection & Logbook",
      "home.monthlyGoal": "Monthly target",
      "action.pauseShare": "Pause Presence",
      "action.resumeShare": "Resume Presence",
      "action.pause15": "Pause 15m",
      "action.pause60": "Pause 1h",
      "action.hideDest": "Hide Destination",
      "action.showDest": "Show Destination",
      "action.discreet": "Discreet Mode",
      "action.demo": "Test Presence (1m Demo)",
      "action.stopDemo": "Stop Demo",
      "demo.job": "Freight",
      "demo.roam": "Free Roam",
      "demo.coach": "Coaches",
      "demo.paused": "Paused",
      "kpi.route": "Route",
      "kpi.cargo": "Cargo",
      "kpi.distance": "Remaining",
      "kpi.truck": "Vehicle",
      "sys.game": "ETS2 Process",
      "sys.plugin": "Telemetry Plugin",
      "sys.discord": "Discord IPC",
      "sys.theme": "Active DLC Theme",
      "stat.trips": "Logged trips",
      "stat.totalKm": "Total driven",
      "stat.weekKm": "This week",
      "stat.countries": "Countries",
      "rec.idle": "Replay recorder ready",
      "rec.recording": "Recording replay…",
      "rec.paused": "Recording paused",
      "rec.start": "Record",
      "rec.stop": "Stop",
      "rec.marker": "+ Marker",
      "trip.mapEyebrow": "EUROPEAN TELEMETRY MAP",
      "trip.mapHeading": "Position & Nearby Cities",
      "trip.center": "Center Truck",
      "trip.telEyebrow": "LIVE READOUT",
      "trip.waiting": "Waiting for telemetry",
      "trip.cargo": "Cargo",
      "trip.remaining": "Remaining distance",
      "trip.planned": "Planned distance",
      "trip.speed": "Speed",
      "trip.location": "Nearby city / Country",
      "trip.vehicle": "Truck / Coach",
      "trip.fuel": "Fuel",
      "trip.rest": "Next rest stop",
      "trip.revenue": "Estimated reward",
      "trip.activityEyebrow": "ETS2 ACTIVITY RECOGNITION",
      "screen.auto": "Auto",
      "screen.map": "World Map",
      "screen.photo": "Photo Mode",
      "screen.customize": "Garage / Customize",
      "journal.eyebrow": "DRIVER LOGBOOK",
      "journal.heading": "Trip Journal & Analytics",
      "journal.tabList": "Logbook",
      "journal.tabAnalytics": "Analytics",
      "journal.tabTrash": "Trash",
      "journal.searchPh": "Search city, cargo, truck, notes, tag…",
      "journal.allKinds": "All trip types",
      "journal.deliveries": "Freight deliveries",
      "journal.coaches": "Coach routes",
      "journal.free": "Free driving",
      "journal.allResults": "All results",
      "journal.delivered": "Delivered",
      "journal.cancelled": "Cancelled",
      "journal.ended": "Session ended",
      "journal.sortDate": "Newest first",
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
      "jd.tags": "Tags (comma separated)",
      "jd.notes": "Notes",
      "jd.favorite": "Mark as favorite",
      "jd.save": "Save Changes",
      "jd.trash": "Move to Trash",
      "jd.restore": "Restore Trip",
      "analytics.daily": "LAST 14 DAYS (DISTANCE)",
      "analytics.topRoutes": "TOP ROUTES",
      "analytics.topCargoes": "TOP CARGOES",
      "analytics.countries": "COUNTRIES CROSSED",
      "replays.eyebrow": "RECORDINGS",
      "replays.heading": "Saved Replays",
      "replays.refresh": "Refresh",
      "replays.active": "Saved",
      "replays.trash": "Trash",
      "replays.empty": "No telemetry recordings saved yet. Enable auto-record or press Record from Home.",
      "replays.playerEyebrow": "PLAYBACK INSPECTOR",
      "replays.selectPrompt": "Select a recording to play back",
      "replays.fav": "Favorite",
      "replays.moveTrash": "Trash",
      "replays.restore": "Restore",
      "replays.routeMap": "ROUTE PATH & MARKERS",
      "replays.speedChart": "SPEED TIMELINE",
      "editor.eyebrow": "CUSTOMIZE DISCORD CARD",
      "editor.heading": "Status Editor & Privacy Presets",
      "editor.reset": "Reset Defaults",
      "editor.modeHeading": "PRESENCE MODE & LANGUAGE",
      "mode.normal": "Normal",
      "mode.stream": "Streamer (No city)",
      "mode.private": "Discreet (Game only)",
      "editor.fieldsHeading": "VISIBLE DETAILS & FLAGS",
      "ed.cargo": "Cargo name",
      "ed.route": "Origin → Destination",
      "ed.city": "Nearby city",
      "ed.country": "Country flag & artwork",
      "ed.distance": "Remaining distance",
      "ed.artwork": "Large cover image",
      "ed.timer": "Elapsed timer",
      "ed.sessionTimer": "Count full session",
      "editor.customHeading": "CUSTOM 4-PHASE TEMPLATES",
      "ed.enableCustom": "Use custom templates",
      "stage.roam": "Free Roam",
      "stage.delivery": "Freight Delivery",
      "stage.coach": "Coach Route",
      "stage.paused": "Paused",
      "editor.presets": "Presets:",
      "preset.standard": "Standard",
      "preset.dispatch": "Dispatch",
      "preset.minimal": "Minimalist",
      "editor.line1": "Top Line (Details)",
      "editor.line2": "Bottom Line (State)",
      "editor.tokens": "CLICKABLE TOKENS (DROP EMPTY · SEPARATE WITH · )",
      "editor.previewEyebrow": "REAL-TIME EVALUATOR",
      "editor.previewHeading": "Discord Card Preview",
      "ed.bytes1": "Top line UTF-8 bytes",
      "ed.bytes2": "Bottom line UTF-8 bytes",
      "ed.tip": "Segments separated by the middot ( · ) are automatically omitted whenever a token has no live value (such as Cargo while free roaming).",
      "themes.eyebrow": "OFFICIAL SCS ARTWORK GALLERY",
      "themes.heading": "ETS2 Map & Expansion Themes",
      "themes.sub": "Nordic Horizons is bundled offline inside the executable. Selecting another DLC caches its official 16:9 key artwork locally under your app data folder.",
      "set.eyebrow": "APPLICATION PREFERENCES",
      "set.heading": "Settings & Integrations",
      "set.tabGeneral": "General & Game",
      "set.tabPrivacy": "Privacy & Alerts",
      "set.tabObs": "OBS Overlay",
      "set.tabData": "Data & Diagnostics",
      "set.appEyebrow": "INTERFACE & BEHAVIOR",
      "set.distanceUnit": "Distance units",
      "set.clockFormat": "Time format",
      "set.closeToTray": "Close button minimizes to system tray",
      "set.closeToTrayDesc": "Suspends WebView2 while hidden so background CPU and RAM usage stays minimal.",
      "set.startup": "Start minimized with Windows",
      "set.startupDesc": "Launches silently to the notification area at Windows login.",
      "set.lowPower": "Low-power polling while minimized & idle",
      "set.reduceMotion": "Reduce UI animations",
      "set.highContrast": "High-contrast borders & text",
      "set.gameEyebrow": "ETS2 INSTALLATION & DRIVER PROFILE",
      "set.gameFolder": "Detected game folder",
      "set.pluginStatus": "Telemetry plugins",
      "set.locateGame": "Locate ETS2 Folder…",
      "set.retryPlugin": "Verify / Reinstall Plugin",
      "set.openPlugins": "Open Plugins Folder",
      "set.disableReader": "Pause ETS2 memory reader",
      "set.disableReaderDesc": "Only keep Discord tools active without polling ETS2 shared memory.",
      "set.driverProfile": "DRIVER PROFILE",
      "set.newDriverPh": "New driver name…",
      "set.addDriver": "Switch / Add",
      "set.goalEyebrow": "MONTHLY LOGBOOK TARGET",
      "set.goalDeliveries": "Count deliveries instead of distance",
      "set.privacyEyebrow": "PRIVACY & SHORTCUTS",
      "set.hideRoaming": "Hide city & country while free roaming",
      "set.hideDelivery": "Hide route & city during deliveries",
      "set.pauseHotkey": "Global hotkey to pause/resume (Ctrl + Alt + F11)",
      "set.destHotkey": "Hide destination hotkey",
      "opt.disabled": "Disabled",
      "set.recEyebrow": "REPLAY RECORDING & LOGBOOK",
      "set.autoRecord": "Automatically record trips to Replays",
      "set.freeDriveLog": "Log free-driving sessions in Trip Journal",
      "set.recLimit": "Replay storage quota (MB, 0 = unlimited)",
      "set.alertsEyebrow": "IN-GAME SCREENS & NOTIFICATIONS",
      "set.recognizeMap": "Detect World Map screen on Discord",
      "set.ocrNote": "Uses local Windows OCR on the foreground ETS2 window; no images leave your PC.",
      "set.recognizePhoto": "Detect Photo Mode on Discord",
      "set.restNotice": "Tray notification when rest stop is due",
      "set.reconnectNotice": "Toast when Discord reconnects",
      "set.fuelThreshold": "Low-fuel tray alert threshold (%, 0 = off)",
      "set.alertMode": "Mute tray alerts",
      "opt.never": "Never",
      "opt.duringJobs": "During jobs",
      "opt.always": "Always",
      "obs.eyebrow": "LOCAL STREAMING OVERLAY",
      "obs.enable": "Enable OBS Studio Browser Source server",
      "obs.desc": "Runs strictly on loopback 127.0.0.1 and never leaks paused or demo states.",
      "obs.url": "Browser Source URL",
      "obs.copy": "Copy",
      "obs.rotate": "Rotate Key",
      "obs.showRoute": "Display route line",
      "obs.showDist": "Display remaining distance",
      "obs.waiting": "Custom standby text in OBS",
      "obs.styleEyebrow": "APPEARANCE IN OBS",
      "obs.position": "Alignment",
      "obs.left": "Left",
      "obs.center": "Center",
      "obs.right": "Right",
      "obs.size": "Card scale (%)",
      "obs.font": "Font size (px)",
      "obs.opacity": "Background opacity",
      "obs.radius": "Corner radius",
      "data.eyebrow": "BACKUPS, STORAGE & CATALOG",
      "data.folder": "Active data folder",
      "data.mode": "Storage mode",
      "data.lastBackup": "Last backup",
      "data.catalog": "City map catalog",
      "data.backupNow": "Create Backup…",
      "data.restore": "Restore Backup…",
      "data.openFolder": "Open Folder",
      "data.togglePortable": "Toggle Portable Mode",
      "data.prune": "Prune Old Replays",
      "data.importCatalog": "Import City Catalog (ProMods/Mod)…",
      "data.resetCatalog": "Use Built-In Catalog",
      "data.autoBackup": "Automatic backup folder",
      "data.chooseFolder": "Choose…",
      "diag.eyebrow": "UPDATES & DIAGNOSTICS",
      "diag.previewChannel": "Include pre-release updates",
      "diag.checkUpdates": "Check App Updates",
      "diag.installUpdate": "Download & Update",
      "diag.checkReader": "Check Reader Release",
      "diag.copyReport": "Copy Diagnostics Report",
      "faq.eyebrow": "FREQUENTLY ASKED QUESTIONS",
      "faq.heading": "FAQ",
      "help.eyebrow": "TROUBLESHOOTING & SHORTCUTS",
      "help.heading": "Help & Quick Guide",
      "about.eyebrow": "DESKTOP CLIENT FOR EURO TRUCK SIMULATOR 2",
      "about.desc": "Lightweight Windows companion for Euro Truck Simulator 2. Reads live SCS Telemetry (freight deliveries, Coaches passenger routes, fuel, cities, countries, replays, and trip analytics) directly on your device with zero manual Discord setup required.",
      "about.github": "GitHub Repository",
      "about.releases": "View Releases",
      "about.openData": "Open Local Data"
    },
    es: {
      "nav.home": "Inicio",
      "nav.trip": "Viaje en vivo",
      "nav.journal": "Diario de viajes",
      "nav.replays": "Repeticiones",
      "nav.editor": "Editor de estado",
      "nav.themes": "Temas DLC",
      "nav.settings": "Ajustes",
      "nav.faq": "Preguntas (FAQ)",
      "nav.help": "Ayuda",
      "nav.about": "Acerca de",
      "nav.quit": "Salir",
      "top.tray": "Minimizar a bandeja",
      "home.eyebrow": "DISCORD RICH PRESENCE",
      "home.cardHeading": "Vista previa en Discord",
      "home.demoScenario": "Escenario de demo:",
      "home.lastCompleted": "VIAJE COMPLETADO",
      "home.viewJournal": "Ver en Diario",
      "home.systemEyebrow": "ESTADO Y ESTADÍSTICAS",
      "home.summaryHeading": "Conexión y bitácora",
      "home.monthlyGoal": "Objetivo mensual",
      "action.pauseShare": "Pausar presencia",
      "action.resumeShare": "Reanudar presencia",
      "action.pause15": "Pausar 15m",
      "action.pause60": "Pausar 1h",
      "action.hideDest": "Ocultar destino",
      "action.showDest": "Mostrar destino",
      "action.discreet": "Modo discreto",
      "action.demo": "Probar presencia (Demo 1m)",
      "action.stopDemo": "Detener demo",
      "demo.job": "Carga",
      "demo.roam": "Conducción libre",
      "demo.coach": "Autocares",
      "demo.paused": "En pausa",
      "kpi.route": "Ruta",
      "kpi.cargo": "Carga",
      "kpi.distance": "Restante",
      "kpi.truck": "Vehículo",
      "sys.game": "Proceso ETS2",
      "sys.plugin": "Plugin de telemetría",
      "sys.discord": "Discord IPC",
      "sys.theme": "Tema DLC activo",
      "stat.trips": "Viajes guardados",
      "stat.totalKm": "Distancia total",
      "stat.weekKm": "Esta semana",
      "stat.countries": "Países",
      "rec.idle": "Grabador de repeticiones listo",
      "rec.recording": "Grabando repetición…",
      "rec.paused": "Grabación en pausa",
      "rec.start": "Grabar",
      "rec.stop": "Detener",
      "rec.marker": "+ Marcador",
      "trip.mapEyebrow": "MAPA EUROPEO DE TELEMETRÍA",
      "trip.mapHeading": "Posición y ciudades cercanas",
      "trip.center": "Centrar camión",
      "trip.telEyebrow": "DATOS EN VIVO",
      "trip.waiting": "Esperando telemetría",
      "trip.cargo": "Carga",
      "trip.remaining": "Distancia restante",
      "trip.planned": "Distancia planificada",
      "trip.speed": "Velocidad",
      "trip.location": "Ciudad cercana / País",
      "trip.vehicle": "Camión / Autocar",
      "trip.fuel": "Combustible",
      "trip.rest": "Próximo descanso",
      "trip.revenue": "Recompensa estimada",
      "trip.activityEyebrow": "RECONOCIMIENTO DE ACTIVIDAD EN ETS2",
      "screen.auto": "Automática",
      "screen.map": "Mapa del mundo",
      "screen.photo": "Modo foto",
      "screen.customize": "Taller / Personalización",
      "journal.eyebrow": "BITÁCORA DEL CONDUCTOR",
      "journal.heading": "Diario de viajes y analíticas",
      "journal.tabList": "Bitácora",
      "journal.tabAnalytics": "Analíticas",
      "journal.tabTrash": "Papelera",
      "journal.searchPh": "Buscar ciudad, carga, camión, nota o etiqueta…",
      "journal.allKinds": "Todos los tipos",
      "journal.deliveries": "Entregas de carga",
      "journal.coaches": "Rutas de autocares",
      "journal.free": "Conducción libre",
      "journal.allResults": "Todos los resultados",
      "journal.delivered": "Entregado",
      "journal.cancelled": "Cancelado",
      "journal.ended": "Sesión finalizada",
      "journal.sortDate": "Más recientes",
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
      "jd.tags": "Etiquetas (separadas por coma)",
      "jd.notes": "Notas",
      "jd.favorite": "Marcar como favorito",
      "jd.save": "Guardar cambios",
      "jd.trash": "Mover a papelera",
      "jd.restore": "Restaurar viaje",
      "analytics.daily": "ÚLTIMOS 14 DÍAS (DISTANCIA)",
      "analytics.topRoutes": "RUTAS FRECUENTES",
      "analytics.topCargoes": "CARGAS PRINCIPALES",
      "analytics.countries": "PAÍSES VISITADOS",
      "replays.eyebrow": "GRABACIONES",
      "replays.heading": "Repeticiones guardadas",
      "replays.refresh": "Actualizar",
      "replays.active": "Guardadas",
      "replays.trash": "Papelera",
      "replays.empty": "No hay repeticiones guardadas aún. Activa la grabación automática o pulsa Grabar en Inicio.",
      "replays.playerEyebrow": "INSPECTOR DE REPRODUCCIÓN",
      "replays.selectPrompt": "Selecciona una grabación para reproducir",
      "replays.fav": "Favorito",
      "replays.moveTrash": "Papelera",
      "replays.restore": "Restaurar",
      "replays.routeMap": "RECORRIDO Y MARCADORES",
      "replays.speedChart": "GRÁFICA DE VELOCIDAD",
      "editor.eyebrow": "PERSONALIZA TU TARJETA DE DISCORD",
      "editor.heading": "Editor de estado y privacidad",
      "editor.reset": "Restablecer",
      "editor.modeHeading": "MODO DE PRESENCIA E IDIOMA",
      "mode.normal": "Normal",
      "mode.stream": "Streamer (Sin ciudad)",
      "mode.private": "Discreto (Solo juego)",
      "editor.fieldsHeading": "DATOS VISIBLES Y BANDERAS",
      "ed.cargo": "Nombre de la carga",
      "ed.route": "Origen → Destino",
      "ed.city": "Ciudad cercana",
      "ed.country": "Bandera y arte del país",
      "ed.distance": "Distancia restante",
      "ed.artwork": "Imagen grande del país/camión",
      "ed.timer": "Cronómetro de tiempo",
      "ed.sessionTimer": "Contar sesión completa",
      "editor.customHeading": "PLANTILLAS PERSONALIZADAS (4 FASES)",
      "ed.enableCustom": "Usar plantillas personalizadas",
      "stage.roam": "Conducción libre",
      "stage.delivery": "Entrega de carga",
      "stage.coach": "Autobús / Coach",
      "stage.paused": "En pausa",
      "editor.presets": "Preajustes:",
      "preset.standard": "Estándar",
      "preset.dispatch": "Despacho",
      "preset.minimal": "Minimalista",
      "editor.line1": "Primera línea (Details)",
      "editor.line2": "Segunda línea (State)",
      "editor.tokens": "VARIABLES DISPONIBLES (SE OCULTAN SI NO HAY DATO · SEPARA CON · )",
      "editor.previewEyebrow": "EVALUADOR EN TIEMPO REAL",
      "editor.previewHeading": "Vista previa de tarjeta",
      "ed.bytes1": "Bytes UTF-8 línea 1",
      "ed.bytes2": "Bytes UTF-8 línea 2",
      "ed.tip": "Los segmentos separados por el punto medio ( · ) se omiten automáticamente cuando una variable no tiene valor en esa fase.",
      "themes.eyebrow": "GALERÍA DE ARTE OFICIAL DE SCS",
      "themes.heading": "Temas de mapas y expansiones de ETS2",
      "themes.sub": "Nordic Horizons viene integrado offline en el ejecutable. Al elegir otro DLC se descarga y guarda localmente su carátula oficial 16:9.",
      "set.eyebrow": "PREFERENCIAS DE LA APLICACIÓN",
      "set.heading": "Ajustes e integraciones",
      "set.tabGeneral": "General y juego",
      "set.tabPrivacy": "Privacidad y avisos",
      "set.tabObs": "Overlay OBS",
      "set.tabData": "Datos y diagnóstico",
      "set.appEyebrow": "INTERFAZ Y COMPORTAMIENTO",
      "set.distanceUnit": "Unidad de distancia",
      "set.clockFormat": "Formato de hora",
      "set.closeToTray": "Cerrar minimiza a la bandeja del sistema",
      "set.closeToTrayDesc": "Suspende WebView2 al ocultarse para que el consumo en segundo plano sea mínimo.",
      "set.startup": "Iniciar minimizado con Windows",
      "set.startupDesc": "Se abre en silencio junto al reloj de Windows.",
      "set.lowPower": "Reducir consumo al minimizar sin entrega activa",
      "set.reduceMotion": "Reducir animaciones",
      "set.highContrast": "Bordes y texto de alto contraste",
      "set.gameEyebrow": "INSTALACIÓN DE ETS2 Y PERFIL DE CONDUCTOR",
      "set.gameFolder": "Carpeta detectada de ETS2",
      "set.pluginStatus": "Plugins de telemetría",
      "set.locateGame": "Localizar carpeta de ETS2…",
      "set.retryPlugin": "Verificar / Reinstalar plugin",
      "set.openPlugins": "Abrir carpeta plugins",
      "set.disableReader": "Pausar lector de memoria de ETS2",
      "set.disableReaderDesc": "Mantiene Discord activo sin consultar la telemetría.",
      "set.driverProfile": "PERFIL DE CONDUCTOR",
      "set.newDriverPh": "Nuevo perfil…",
      "set.addDriver": "Cambiar / Añadir",
      "set.goalEyebrow": "META MENSUAL DE BITÁCORA",
      "set.goalDeliveries": "Contar entregas en lugar de kilómetros",
      "set.privacyEyebrow": "PRIVACIDAD Y ATAJOS GLOBALES",
      "set.hideRoaming": "Ocultar ciudad y país en conducción libre",
      "set.hideDelivery": "Ocultar ruta y ciudad durante entregas",
      "set.pauseHotkey": "Atajo global para pausar/reanudar (Ctrl + Alt + F11)",
      "set.destHotkey": "Atajo para ocultar destino",
      "opt.disabled": "Desactivado",
      "set.recEyebrow": "GRABACIÓN Y DIARIO",
      "set.autoRecord": "Grabar automáticamente cada entrega",
      "set.freeDriveLog": "Guardar conducción libre en el Diario",
      "set.recLimit": "Límite de almacenamiento (MB, 0 = sin límite)",
      "set.alertsEyebrow": "PANTALLAS DEL JUEGO Y AVISOS",
      "set.recognizeMap": "Detectar mapa del mundo en Discord",
      "set.ocrNote": "Usa el OCR local de Windows sobre la ventana de ETS2; no envía imágenes fuera de tu equipo.",
      "set.recognizePhoto": "Detectar modo foto en Discord",
      "set.restNotice": "Avisar cuando falte poco para descansar",
      "set.reconnectNotice": "Avisar cuando Discord se reconecte",
      "set.fuelThreshold": "Aviso de combustible bajo (%, 0 = desactivado)",
      "set.alertMode": "Silenciar notificaciones",
      "opt.never": "Nunca",
      "opt.duringJobs": "Durante entregas",
      "opt.always": "Siempre",
      "obs.eyebrow": "FUENTE DE NAVEGADOR LOCAL PARA DIRECTOS",
      "obs.enable": "Activar servidor local para OBS Studio",
      "obs.desc": "Funciona solo en 127.0.0.1 y nunca filtra pausas ni pruebas locales.",
      "obs.url": "URL para OBS Browser Source",
      "obs.copy": "Copiar",
      "obs.rotate": "Rotar clave",
      "obs.showRoute": "Mostrar línea de ruta",
      "obs.showDist": "Mostrar distancia restante",
      "obs.waiting": "Texto en espera para OBS",
      "obs.styleEyebrow": "DISEÑO EN OBS",
      "obs.position": "Alineación",
      "obs.left": "Izquierda",
      "obs.center": "Centro",
      "obs.right": "Derecha",
      "obs.size": "Escala de tarjeta (%)",
      "obs.font": "Tamaño de fuente (px)",
      "obs.opacity": "Opacidad de fondo",
      "obs.radius": "Radio de bordes",
      "data.eyebrow": "COPIAS DE SEGURIDAD Y CATÁLOGOS",
      "data.folder": "Carpeta de datos actual",
      "data.mode": "Modo de almacenamiento",
      "data.lastBackup": "Última copia de seguridad",
      "data.catalog": "Catálogo de ciudades",
      "data.backupNow": "Crear copia ahora…",
      "data.restore": "Restaurar copia…",
      "data.openFolder": "Abrir carpeta",
      "data.togglePortable": "Cambiar modo portátil",
      "data.prune": "Limpiar repeticiones antiguas",
      "data.importCatalog": "Importar catálogo de mapa (ProMods/Mod)…",
      "data.resetCatalog": "Usar catálogo integrado",
      "data.autoBackup": "Carpeta de copias automáticas",
      "data.chooseFolder": "Elegir…",
      "diag.eyebrow": "ACTUALIZACIONES Y DIAGNÓSTICO",
      "diag.previewChannel": "Incluir versiones preliminares",
      "diag.checkUpdates": "Buscar actualizaciones",
      "diag.installUpdate": "Descargar y actualizar",
      "diag.checkReader": "Comprobar versión del lector",
      "diag.copyReport": "Copiar informe de diagnóstico",
      "faq.eyebrow": "PREGUNTAS FRECUENTES",
      "faq.heading": "Preguntas frecuentes",
      "help.eyebrow": "SOLUCIÓN DE PROBLEMAS Y ATAJOS",
      "help.heading": "Ayuda y guía rápida",
      "about.eyebrow": "CLIENTE DE ESCRITORIO PARA EURO TRUCK SIMULATOR 2",
      "about.desc": "Acompañante ligero para Windows y Euro Truck Simulator 2. Lee la telemetría SCS en tiempo real (entregas, rutas de autocares, combustible, ciudades, países, repeticiones y analíticas) directamente en tu PC y sin configuración manual en Discord.",
      "about.github": "Repositorio en GitHub",
      "about.releases": "Ver versiones",
      "about.openData": "Abrir carpeta de datos"
    }
  };

  const FAQ_ITEMS = {
    en: [
      { q: "How does Discord connection work automatically?", a: "ETS2 Discord Presence ships with its public Discord Application ID built in. As soon as Discord Desktop is running on your PC, your Rich Presence card connects over local IPC with zero manual setup." },
      { q: "How are DLC backgrounds loaded and stored?", a: "Nordic Horizons is bundled offline inside the single .exe. When you select Iceland, Ireland, Coaches, Greece, West Balkans, or any other official SCS DLC theme, its 16:9 artwork is fetched once over HTTPS and cached locally under %APPDATA%\\ETS2DiscordPresence\\cache\\themes." },
      { q: "Do telemetry and gameplay screenshots leave my computer?", a: "Never. Shared memory from RenCloud scs-telemetry and coach-telemetry is read strictly inside Windows local memory, and optional World Map / Photo Mode detection uses Windows local OCR offline." },
      { q: "What happens when I close the window?", a: "By default, closing minimizes to the Windows system tray and suspends the WebView2 UI process so RAM and CPU remain minimal while driving. Click Quit App in the sidebar or tray menu to exit completely." }
    ],
    es: [
      { q: "¿Cómo se conecta automáticamente a Discord?", a: "ETS2 Discord Presence incluye integrado su Application ID público. Solo necesitas tener Discord de escritorio abierto en tu PC y la presencia se enlaza por IPC local sin registrar aplicaciones ni pegar claves." },
      { q: "¿Cómo funcionan los fondos de temas DLC?", a: "Nordic Horizons viene integrado offline dentro del mismo .exe. Cuando eliges Islandia, Irlanda, Coaches, Grecia, Balcanes o cualquier otro DLC oficial, su carátula 16:9 se descarga una sola vez por HTTPS y queda guardada en caché local." },
      { q: "¿Se envían mis datos de viaje o capturas a internet?", a: "Nunca. Toda la telemetría de RenCloud y autocares se lee exclusivamente en memoria local, los diarios se guardan en JSON en tu equipo y el reconocimiento opcional del mapa o modo foto usa el OCR local de Windows." },
      { q: "¿Qué ocurre al pulsar el botón cerrar?", a: "De forma predeterminada la ventana se oculta a la bandeja del sistema y suspende WebView2 para no consumir recursos mientras conduces. Usa Salir en la barra lateral o en el menú de la bandeja para cerrar el programa por completo." }
    ]
  };

  const HELP_CARDS = {
    en: [
      { t: "ETS2 running but Home stays on Waiting", p: "When first launched with ETS2 already open, go to Settings → General & Game and click Verify / Reinstall Plugin, then restart ETS2 so scs-telemetry loads inside Euro Truck Simulator 2." },
      { t: "Discord shows nothing even when Connected", p: "Open Discord User Settings → Activity Privacy and make sure 'Share my detected activity with others' is toggled ON. Then click Test Presence (1m Demo) on Home to verify instantly." },
      { t: "Map / Photo detection", p: "For World Map or Photo Mode detection, run ETS2 in Borderless Windowed mode and ensure a Windows OCR language pack is installed in Windows Time & Language settings." },
      { t: "Keyboard & Tray Shortcuts", p: "Ctrl + Alt + F7/F8/F9 toggles destination privacy when configured; Ctrl + Alt + F11 toggles sharing pause; Ctrl + Alt + F12 inserts a manual bookmark while recording a replay." }
    ],
    es: [
      { t: "ETS2 está abierto pero aparece En espera", p: "Si instalaste la app con ETS2 ya abierto, ve a Ajustes → General y juego y pulsa Verificar / Reinstalar plugin; después reinicia ETS2 para que el juego cargue scs-telemetry." },
      { t: "Discord conectado pero sin actividad", p: "En Discord → Ajustes de usuario → Privacidad de actividad, asegúrate de tener activada la opción para compartir tu actividad detectada. Prueba el botón Demo 1m en Inicio para verificar al instante." },
      { t: "Detección de Mapa / Modo foto", p: "Usa ETS2 en modo Ventana sin bordes y verifica que Windows tenga instalado un idioma de reconocimiento de texto (OCR)." },
      { t: "Atajos de teclado rápidos", p: "Ctrl + Alt + F7/F8/F9 oculta el destino (configurable en Privacidad); Ctrl + Alt + F11 pausa o reanuda Discord; Ctrl + Alt + F12 añade un marcador manual durante una grabación." }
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

  function action(name, extra = {}) {
    return apiPost("/api/action", { action: name, ...extra });
  }

  function saveConfig(patch) {
    return apiPost("/api/config", patch);
  }

  function t(key) {
    return (I18N[lang] && I18N[lang][key]) || I18N.en[key] || key;
  }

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
    setTimeout(() => el.remove(), 3500);
  }

  function hexToRgba(hex, alpha) {
    const clean = (hex || "#7baee0").replace("#", "");
    const n = parseInt(clean.length === 3 ? clean.replace(/(.)/g, "$1$1") : clean, 16);
    if (Number.isNaN(n)) return `rgba(123, 174, 224, ${alpha})`;
    const r = (n >> 16) & 255;
    const g = (n >> 8) & 255;
    const b = n & 255;
    return `rgba(${r}, ${g}, ${b}, ${alpha})`;
  }

  function applyTheme(themeId, themes) {
    const found = (themes || []).find((th) => th.id === themeId) || (themes || [])[0];
    if (found) {
      document.documentElement.style.setProperty("--accent", found.accent);
      document.documentElement.style.setProperty("--warm", found.warm);
      document.documentElement.style.setProperty("--accent-bg", hexToRgba(found.accent, 0.16));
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
    const navBtn = document.querySelector(`.nav-item[data-tab="${currentTab}"] span`);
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
          { t: "Arquitectura 100 % local", p: "Lectura directa de telemetría SCS (RenCloud V1.12.1 + Coach Telemetry), WebView2 integrado en .NET 10, cero telemetría externa." },
          { t: "Seguridad y distribución", p: "Ejecutable único portátil para Windows x64, código abierto bajo licencia MIT, firma y checksums SHA-256 publicados en cada Release." }
        ]
      : [
          { t: "100% Local Architecture", p: "Direct SCS shared-memory reading (RenCloud V1.12.1 + Coach Telemetry) hosted in .NET 10 WebView2 with zero external cloud tracking." },
          { t: "Trusted Distribution", p: "Single portable Windows x64 executable, MIT open-source codebase, verifiable builds & SHA256SUMS.txt on every GitHub release." }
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
    document.querySelectorAll(".nav-item").forEach((b) => b.classList.toggle("active", b.dataset.tab === tab));
    document.querySelectorAll(".tab-panel").forEach((p) => p.classList.toggle("active", p.id === `tab-${tab}`));
    const navBtn = document.querySelector(`.nav-item[data-tab="${tab}"] span`);
    if (navBtn) $("page-title").textContent = navBtn.textContent;

    if (tab === "trip") {
      ensureMapCities().then(drawLiveMap);
    } else if (tab === "journal") {
      loadJournal();
    } else if (tab === "replays") {
      loadReplayList();
    } else if (tab === "editor") {
      syncEditorInputsFromState();
      triggerPreview();
    } else if (tab === "settings") {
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

    $("brand-version").textContent = `v${next.version || "1.0.0"}`;
    $("about-version").textContent = `v${next.version || "1.0.0"} · Automatic Discord Presence · Local-only telemetry`;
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
      if (s.runtime.canLocateGame) {
        btnLabel = t("set.locateGame");
        onClick = () => action("locateGame");
      } else {
        btnLabel = t("set.retryPlugin");
        onClick = () => action("retryGameSetup");
      }
    } else if (s.runtime.restartNeeded) {
      title.textContent = lang === "es" ? "Reinicio del juego necesario" : "Restart ETS2";
      msg = lang === "es"
        ? "Se instaló o actualizó el plugin de telemetría. Reinicia Euro Truck Simulator 2 para activarlo."
        : "The telemetry plugin was installed/updated. Restart Euro Truck Simulator 2 to activate it.";
    } else if (s.runtime.settingsError || s.runtime.quotaWarning) {
      title.textContent = lang === "es" ? "Aviso" : "Notice";
      msg = s.runtime.settingsError || s.runtime.quotaWarning;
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
    dot.className = "dot " + (s.discord.status === "connected" ? "ok" : s.discord.status === "reconnecting" ? "warn" : "");
    $("mini-title").textContent = s.telemetry
      ? (s.telemetry.onJob ? `${s.telemetry.origin || "?"} → ${s.telemetry.destination || "?"}` : (s.telemetry.countryName || s.runtime.gamePhaseLabel))
      : `ETS2 · ${s.runtime.gamePhaseLabel}`;
    $("mini-sub").textContent = `Discord: ${s.discord.statusLabel}`;
  }

  function renderHome(s) {
    const dot = $("home-discord-dot");
    dot.className = "dot " + (s.discord.status === "connected" ? "ok" : s.discord.status === "reconnecting" ? "warn" : "");
    $("home-discord-label").textContent = s.discord.statusLabel;

    $("home-card-app").textContent = s.presence.activityName || "Euro Truck Simulator 2";
    $("home-card-details").textContent = s.presence.details || (lang === "es" ? "Sin actividad activa" : "No active session yet");
    $("home-card-state").textContent = s.presence.state || (lang === "es" ? "Abre Euro Truck Simulator 2 o inicia una demo rápida" : "Launch Euro Truck Simulator 2 or start a quick demo below");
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
    shareBtn.classList.toggle("is-on", pauseActive);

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

    const tel = s.telemetry;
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
    $("sys-plugin").textContent = s.runtime.lastRevision
      ? `RenCloud rev ${s.runtime.lastRevision}`
      : (s.runtime.gamePrepared ? `Ready (bundled ${s.runtime.bundledReaderVersion})` : (lang === "es" ? "Pendiente" : "Pending"));
    $("sys-discord").textContent = s.discord.statusLabel;

    const activeTheme = (s.themes || []).find((th) => th.id === s.settings.dlcTheme);
    $("sys-theme").textContent = activeTheme ? (lang === "es" ? activeTheme.nameEs : activeTheme.nameEn) : "Nordic Horizons";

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

    const recDot = $("rec-dot");
    recDot.className = "dot " + (s.runtime.recordingActive ? (s.runtime.recordingPaused ? "warn" : "err") : "");
    $("rec-label").textContent = s.runtime.recordingActive
      ? `${s.runtime.recordingPaused ? t("rec.paused") : t("rec.recording")} (${s.runtime.recordingFrames})`
      : t("rec.idle");
    $("btn-toggle-rec").textContent = s.runtime.recordingActive ? t("rec.stop") : t("rec.start");
    $("btn-marker-rec").classList.toggle("hidden", !s.runtime.recordingActive);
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

    // Subtle map grid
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

    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#7baee0";
    const warm = getComputedStyle(document.documentElement).getPropertyValue("--warm").trim() || "#e5a93c";

    if (tel && tel.onJob && destPos) {
      const [dx, dy] = toScreen(destPos[0], destPos[1]);
      const [tx, ty] = toScreen(tel.x, tel.z);
      ctx.save();
      ctx.setLineDash([5, 5]);
      ctx.strokeStyle = hexToRgba(warm, 0.65);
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
      ctx.fillStyle = hexToRgba(accent, 0.24);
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
      : (lang === "es" ? "Mapa interactivo · Arrastra para explorar Europa" : "Interactive map · Drag to explore Europe");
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

    journalItemsMap.clear();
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
      journalItemsMap.set(e.id, e);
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
      const s1 = document.createElement("span");
      s1.textContent = k;
      const s2 = document.createElement("span");
      s2.textContent = v;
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
    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#7baee0";

    series.forEach((d, idx) => {
      const x = padL + idx * (plotW / series.length) + 3;
      const bh = Math.round((d.km / maxKm) * plotH);
      const y = padT + plotH - bh;
      ctx.fillStyle = d.km > 0 ? accent : "rgba(255,255,255,0.06)";
      ctx.fillRect(x, Math.min(y, padT + plotH - 2), barW, Math.max(2, bh));
      if (idx % 3 === 0 || idx === series.length - 1) {
        ctx.fillStyle = "#8d98ab";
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
        const a = document.createElement("span");
        a.textContent = labelFn(item);
        const b = document.createElement("span");
        b.className = "mono";
        b.textContent = valFn(item);
        row.append(a, b);
        host.appendChild(row);
      });
    };

    renderRank("analytics-routes", an.topRoutes, (x) => x.route, (x) => `${fmtDist(x.km)} (${x.count})`);
    renderRank("analytics-cargoes", an.topCargoes, (x) => x.cargo, (x) => `${x.count}× · ${fmtDist(x.km)}`);
    renderRank("analytics-countries", an.countries, (x) => `${x.name} (${x.code})`, (x) => `${x.count} ${lang === "es" ? "viajes" : "trips"}`);
  }

  // REPLAYS
  async function loadReplayList() {
    try {
      replayList = await apiGet("/api/replays");
      renderReplayList();
    } catch { }
  }

  function renderReplayList() {
    const items = replayView === "trash" ? (replayList.trashed || []) : (replayList.active || []);
    const host = $("replay-list");
    host.replaceChildren();
    $("replay-empty").classList.toggle("hidden", items.length > 0);

    items.forEach((item) => {
      const btn = document.createElement("button");
      btn.type = "button";
      btn.className = "replay-item" + (replayActiveFile === item.file ? " active" : "");
      btn.onclick = () => openReplay(item.file, replayView === "trash", item.favorite);

      const top = document.createElement("div");
      top.className = "row-between";
      const title = document.createElement("strong");
      title.textContent = item.origin && item.destination ? `${item.origin} → ${item.destination}` : item.file;
      const fav = document.createElement("span");
      fav.style.color = "var(--warm)";
      fav.textContent = item.favorite ? "★" : "";
      top.append(title, fav);

      const sub = document.createElement("div");
      sub.className = "small muted mono";
      sub.textContent = `${fmtClock(item.durationMs)} · ${item.frameCount} pts · ${(item.bytes / 1024).toFixed(0)} KB`;
      btn.append(top, sub);
      host.appendChild(btn);
    });
  }

  async function openReplay(file, trashed, favorite) {
    stopReplayPlayback();
    replayActiveFile = file;
    replayActiveTrashed = trashed;
    renderReplayList();
    try {
      const data = await apiGet(`/api/replays/load?file=${encodeURIComponent(file)}&trash=${trashed ? "1" : "0"}`);
      replayData = { ...data, favorite };
      replayPosMs = 0;
      $("replay-player-title").textContent = data.metadata?.origin && data.metadata?.destination
        ? `${data.metadata.origin} → ${data.metadata.destination}`
        : data.file;
      $("replay-head-actions").classList.remove("hidden");
      $("btn-replay-fav").textContent = favorite ? "★ " + t("replays.fav") : t("replays.fav");
      $("btn-replay-trash").textContent = trashed ? t("replays.restore") : t("replays.moveTrash");
      $("replay-stage").classList.remove("hidden");
      $("replay-seek").max = String(Math.max(100, data.durationMs || 100));
      $("replay-seek").value = "0";
      await action("setReplayOpen", { open: true });
      renderReplayFrame();
    } catch {
      showToast(lang === "es" ? "No se pudo abrir la repetición" : "Failed to load recording");
    }
  }

  function stopReplayPlayback() {
    replayPlaying = false;
    if (replayRaf) cancelAnimationFrame(replayRaf);
    replayRaf = 0;
    $("btn-replay-play").textContent = "Play";
  }

  function stepReplay(ts) {
    if (!replayPlaying || !replayData) return;
    if (!replayLastTick) replayLastTick = ts;
    const dt = (ts - replayLastTick) * Number($("replay-speed").value || "1");
    replayLastTick = ts;
    replayPosMs += dt;
    if (replayPosMs >= replayData.durationMs) {
      replayPosMs = replayData.durationMs;
      stopReplayPlayback();
    }
    $("replay-seek").value = String(Math.round(replayPosMs));
    renderReplayFrame();
    if (replayPlaying) replayRaf = requestAnimationFrame(stepReplay);
  }

  function renderReplayFrame() {
    if (!replayData || !replayData.frames?.length) return;
    const frames = replayData.frames;
    let idx = 0;
    for (let i = 0; i < frames.length; i++) {
      if (frames[i].elapsedMs <= replayPosMs) idx = i;
      else break;
    }
    const cur = frames[idx];
    $("replay-time-label").textContent = `${fmtClock(replayPosMs)} / ${fmtClock(replayData.durationMs)}`;

    // Meta
    const metaHost = $("replay-frame-meta");
    metaHost.replaceChildren();
    const pairs = [
      [t("kpi.route"), cur.origin && cur.destination ? `${cur.origin} → ${cur.destination}` : "—"],
      [t("kpi.cargo"), cur.coach ? t("demo.coach") : (cur.cargo || "—")],
      [t("trip.speed"), cur.speedKph != null ? `${cur.speedKph} km/h` : "—"],
      [t("kpi.distance"), cur.remainingKm != null ? fmtDist(cur.remainingKm, 1) : "—"],
      [t("kpi.truck"), cur.truck || "—"],
      [t("trip.fuel"), cur.fuelPercent != null ? `${cur.fuelPercent}%` : "—"]
    ];
    pairs.forEach(([k, v]) => {
      const r = document.createElement("div");
      r.className = "kv-row";
      const s1 = document.createElement("span"); s1.textContent = k;
      const s2 = document.createElement("span"); s2.textContent = v;
      r.append(s1, s2);
      metaHost.appendChild(r);
    });

    // Draw route path canvas
    const mapC = $("replay-map-canvas");
    const { ctx: mCtx, w: mw, h: mh } = setupHiDpiCanvas(mapC);
    mCtx.fillStyle = "#090c12";
    mCtx.fillRect(0, 0, mw, mh);
    const coords = frames.filter((f) => f.x != null && f.z != null);
    if (coords.length > 1) {
      let minX = Infinity, maxX = -Infinity, minZ = Infinity, maxZ = -Infinity;
      coords.forEach((p) => {
        if (p.x < minX) minX = p.x; if (p.x > maxX) maxX = p.x;
        if (p.z < minZ) minZ = p.z; if (p.z > maxZ) maxZ = p.z;
      });
      const pad = 22;
      const spanX = Math.max(100, maxX - minX);
      const spanZ = Math.max(100, maxZ - minZ);
      const scale = Math.min((mw - pad * 2) / spanX, (mh - pad * 2) / spanZ);
      const ox = mw / 2 - ((minX + maxX) / 2) * scale;
      const oz = mh / 2 - ((minZ + maxZ) / 2) * scale;
      const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#7baee0";
      const warm = getComputedStyle(document.documentElement).getPropertyValue("--warm").trim() || "#e5a93c";

      mCtx.strokeStyle = hexToRgba(accent, 0.72);
      mCtx.lineWidth = 2.2;
      mCtx.beginPath();
      coords.forEach((p, i) => {
        const px = p.x * scale + ox, py = p.z * scale + oz;
        if (i === 0) mCtx.moveTo(px, py); else mCtx.lineTo(px, py);
      });
      mCtx.stroke();

      coords.filter((p) => p.marker || p.ev).forEach((p) => {
        mCtx.fillStyle = warm;
        mCtx.beginPath();
        mCtx.arc(p.x * scale + ox, p.z * scale + oz, 4, 0, Math.PI * 2);
        mCtx.fill();
      });

      if (cur.x != null && cur.z != null) {
        mCtx.fillStyle = "#ffffff";
        mCtx.beginPath();
        mCtx.arc(cur.x * scale + ox, cur.z * scale + oz, 5.5, 0, Math.PI * 2);
        mCtx.fill();
      }
    }

    // Draw speed canvas
    const spdC = $("replay-speed-canvas");
    const { ctx: sCtx, w: sw, h: sh } = setupHiDpiCanvas(spdC);
    sCtx.fillStyle = "#090c12";
    sCtx.fillRect(0, 0, sw, sh);
    const maxSpd = Math.max(90, ...frames.map((f) => f.speedKph || 0));
    const dur = Math.max(1, replayData.durationMs);
    const accent = getComputedStyle(document.documentElement).getPropertyValue("--accent").trim() || "#7baee0";
    const warm = getComputedStyle(document.documentElement).getPropertyValue("--warm").trim() || "#e5a93c";
    sCtx.strokeStyle = accent;
    sCtx.lineWidth = 1.8;
    sCtx.beginPath();
    frames.forEach((f, i) => {
      const fx = 10 + (f.elapsedMs / dur) * (sw - 20);
      const fy = sh - 16 - ((f.speedKph || 0) / maxSpd) * (sh - 30);
      if (i === 0) sCtx.moveTo(fx, fy); else sCtx.lineTo(fx, fy);
    });
    sCtx.stroke();

    const cx = 10 + (replayPosMs / dur) * (sw - 20);
    sCtx.strokeStyle = warm;
    sCtx.lineWidth = 1.5;
    sCtx.beginPath();
    sCtx.moveTo(cx, 8);
    sCtx.lineTo(cx, sh - 10);
    sCtx.stroke();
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

    const pt = (s.phaseTemplates && s.phaseTemplates[editorStage]) || { first: "", second: "" };
    $("ed-line1").value = pt.first || "";
    $("ed-line2").value = pt.second || "";
    $("ed-line1").disabled = !s.useCustomTemplates;
    $("ed-line2").disabled = !s.useCustomTemplates;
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

  // DLC THEMES GALLERY
  function renderThemes(s) {
    const grid = $("theme-grid");
    grid.replaceChildren();
    const list = s.themes || [];
    $("themes-count-lbl").textContent = `${list.length} ${lang === "es" ? "temas" : "themes"}`;
    const activeId = s.settings.dlcTheme;

    list.forEach((th) => {
      const card = document.createElement("button");
      card.type = "button";
      card.className = "theme-card" + (th.id === activeId ? " active" : "");
      card.onclick = async () => {
        await saveConfig({ dlcTheme: th.id });
        showToast((lang === "es" ? th.nameEs : th.nameEn) + (lang === "es" ? " activado" : " applied"));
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
      const tTag = document.createElement("div");
      tTag.className = "theme-tag";
      tTag.textContent = lang === "es" ? th.tagEs : th.tagEn;
      const tName = document.createElement("div");
      tName.className = "theme-name";
      tName.textContent = lang === "es" ? th.nameEs : th.nameEn;
      const tDesc = document.createElement("div");
      tDesc.className = "theme-desc";
      tDesc.textContent = lang === "es" ? th.descEs : th.descEn;

      body.append(tTag, tName, tDesc);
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
    $("set-autoRecord").checked = !!st.autoRecord;
    $("set-freeDriveLog").checked = !!st.journalFreeDrive;
    $("set-recLimit").value = String(st.recordingLimitMb || 0);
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
    // Sidebar nav
    document.querySelectorAll(".nav-item").forEach((btn) => {
      btn.onclick = () => switchTab(btn.dataset.tab);
    });
    $("mini-status-btn").onclick = () => switchTab(state?.telemetry ? "trip" : "home");
    $("btn-quit").onclick = () => action("quit");
    $("btn-tray").onclick = () => action("hideToTray");

    // Language switch
    document.querySelectorAll(".lang-btn").forEach((btn) => {
      btn.onclick = async () => {
        lang = btn.dataset.lang;
        applyTranslations();
        if (state) updateState({ ...state, language: lang });
        await saveConfig({ language: lang });
      };
    });

    // Home actions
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
    $("btn-toggle-rec").onclick = () => action("toggleRecording");
    $("btn-marker-rec").onclick = () => action("addMarker");

    // Live trip map & screens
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

    // Replays
    $("btn-replays-refresh").onclick = loadReplayList;
    document.querySelectorAll("[data-rview]").forEach((b) => {
      b.onclick = () => {
        replayView = b.dataset.rview;
        document.querySelectorAll("[data-rview]").forEach((x) => x.classList.toggle("active", x === b));
        renderReplayList();
      };
    });
    $("btn-replay-play").onclick = () => {
      if (!replayData) return;
      if (replayPlaying) {
        stopReplayPlayback();
      } else {
        if (replayPosMs >= replayData.durationMs) replayPosMs = 0;
        replayPlaying = true;
        replayLastTick = 0;
        $("btn-replay-play").textContent = lang === "es" ? "Pausa" : "Pause";
        replayRaf = requestAnimationFrame(stepReplay);
      }
    };
    $("replay-seek").oninput = () => {
      replayPosMs = Number($("replay-seek").value || "0");
      renderReplayFrame();
    };
    $("btn-replay-fav").onclick = async () => {
      if (!replayData) return;
      const nextFav = !replayData.favorite;
      await apiPost("/api/replays", { op: "favorite", file: replayData.file, favorite: nextFav });
      replayData.favorite = nextFav;
      $("btn-replay-fav").textContent = nextFav ? "★ " + t("replays.fav") : t("replays.fav");
      loadReplayList();
    };
    $("btn-replay-trash").onclick = async () => {
      if (!replayData) return;
      await apiPost("/api/replays", { op: replayActiveTrashed ? "restore" : "trash", file: replayData.file });
      stopReplayPlayback();
      replayData = null;
      replayActiveFile = null;
      $("replay-stage").classList.add("hidden");
      $("replay-head-actions").classList.add("hidden");
      await action("setReplayOpen", { open: false });
      loadReplayList();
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
      $("ed-line1").disabled = !$("ed-useCustom").checked;
      $("ed-line2").disabled = !$("ed-useCustom").checked;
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
        $("ed-line1").disabled = false;
        $("ed-line2").disabled = false;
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

    // Settings controls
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
      ["set-autoRecord", "autoRecord"], ["set-freeDriveLog", "journalFreeDrive"],
      ["set-recognizeMap", "recognizeMap"], ["set-recognizePhoto", "recognizePhoto"],
      ["set-restNotice", "restNotice"], ["set-reconnectNotice", "reconnectNotice"],
      ["set-previewUpdates", "previewUpdates"]
    ];
    simpleSetChecks.forEach(([id, key]) => {
      $(id).onchange = () => saveConfig({ [key]: $(id).checked });
    });
    $("set-privacyShortcut").onchange = () => saveConfig({ privacyShortcut: Number($("set-privacyShortcut").value) });
    $("set-alertMode").onchange = () => saveConfig({ alertMode: $("set-alertMode").value });
    $("set-recLimit").onchange = () => saveConfig({ recordingLimitMb: Number($("set-recLimit").value || "0") });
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
    $("btn-prune-storage").onclick = () => action("pruneStorage");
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
      showToast(lang === "es" ? "Informe de diagnóstico copiado" : "Diagnostics copied to clipboard");
    };

    // About buttons
    $("btn-about-github").onclick = () => action("openExternal", { url: "https://github.com/JesusCenMon/ETS2-Discord-Presence" });
    $("btn-about-releases").onclick = () => action("openExternal", { url: "https://github.com/JesusCenMon/ETS2-Discord-Presence/releases" });
    $("btn-about-data").onclick = () => action("openDataFolder");

    window.addEventListener("resize", () => {
      if (currentTab === "trip") drawLiveMap();
      if (currentTab === "replays" && replayData) renderReplayFrame();
    });
  }

  function startSse() {
    const es = new EventSource(`/api/events?token=${encodeURIComponent(TOKEN)}`);
    es.onmessage = (ev) => {
      try {
        const next = JSON.parse(ev.data);
        updateState(next);
      } catch { }
    };
    es.onerror = () => {
      setTimeout(() => {
        apiGet("/api/state").then(updateState).catch(() => { });
      }, 1500);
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
