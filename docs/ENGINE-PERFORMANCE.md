# Medición y verificación del motor

La instrumentación usa el medidor local `ETS2DiscordPresence` de .NET. Registra duraciones, tamaños y contadores. No incluye coordenadas, nombres de conductor, rutas, credenciales ni capturas. Los resultados se consultan con herramientas locales y no se envían a un servidor.

## Medición reproducible

- Con la app abierta, elegir un escenario estable y medir 60 segundos con `pwsh -File scripts/measure-engine.ps1 -ProcessId <PID> -Scenario JuegoCerrado -OutputFile medicion.json`. Repetir con `Conduccion`, `Bandeja` y `DiarioGrande`, usando el mismo equipo, duración y datos al comparar dos builds.
- Para separar el costo de lectura, construcción del estado y guardado, conectar una sesión de diagnóstico al proceso y seleccionar el medidor `ETS2DiscordPresence`. El runtime expone por separado sus contadores de memoria y GC. `ets2.sse.enqueued` mide bytes encolados por cliente, incluidos eventos que luego se reemplazan, no bytes escritos al socket.
- Para medir arranque desde código administrado hasta `Shown`, iniciar la captura antes de abrir la aplicación y registrar `ets2.window.startup.duration`. La métrica excluye el arranque nativo anterior a `Main` y no indica cuándo termina de cargar WebView2. Medir por separado primer arranque y arranques con caché.
- Ejecutar `dotnet run --project tests/Ets2DiscordPresence.UiChecks -c Release -- --benchmark` para medir guardado de ediciones sobre diarios temporales de 1.000, 10.000 y 50.000 viajes. No usa diarios reales.

Referencia local con .NET 10.0.11 y 16 procesadores lógicos. Una edición inicial y seis ediciones siguientes por tamaño y método. Ambos métodos escriben el mismo contenido. Las asignaciones se miden en el hilo de guardado síncrono del benchmark y no equivalen a memoria total del proceso.

| Viajes | Tiempo mediano, búfer / streaming | Asignaciones medianas, búfer / streaming |
| --- | ---: | ---: |
| 1.000 | 3,37 / 2,74 ms | 1.360.784 / 1.584 B |
| 10.000 | 24,28 / 28,79 ms | 13.592.172 / 5.704 B |
| 50.000 | 61,34 / 51,39 ms | 67.951.792 / 5.704 B |

La comparación corresponde a una edición síncrona. El tiempo depende del equipo y varió por tamaño. El guardado automático ahora lleva la serialización y escritura a un trabajador. Una prueba bloquea ese trabajador a propósito y verifica que las nuevas muestras progresan y el último viaje se guarda al cerrar.

## Cobertura de la iteración

| Área del plan | Implementación o verificación nueva | Validación pendiente |
| --- | --- | --- |
| 1–10. Rendimiento | Script de CPU/memoria, medidor .NET y referencia sintética del diario | Capturas en una sesión real, trazas de asignaciones y prueba de varias horas |
| 11–20. Telemetría | Dos búferes reutilizables, deduplicación, reapertura por cambio de proceso y descarte de valores no finitos | Reinicio real del juego y transiciones interactivas de carga/autocar |
| 21–30. Discord | Menos envíos repetidos, última actividad pendiente y demo sujeta a la pausa y privacidad | Reconexión real y validación de todos los escenarios de privacidad |
| 31–40. Eventos | Escrituras asíncronas, cola de un estado por cliente, deduplicación, límites, cancelación y prueba de cliente lento | Medir latencia sostenida en el proceso real |
| 41–50. Diario | Guardado automático fuera del ciclo, espera acotada al cerrar, consultas reutilizables, CSV en streaming | Ensayo de cierre con disco saturado y pruebas de recuperación con perfiles reales |
| 51–60. Datos | Lectura comprimida por bloques con límites y caché de cabeceras. Las copias automáticas guardan primero el diario cuando toca generar una copia | Cobertura adicional de restauración, portátil y retención durante grabaciones reales |
| 61–70. Portadas | Descarga compartida por archivo tras elegir el tema, validación JPEG, límite de caché y pruebas de respuestas inválidas | Ensayo controlado de respuestas lentas y caducidad con el proveedor |
| 71–80. Arquitectura | Separación de la API del diario, métricas sin datos personales y cancelación de solicitudes al cerrar | Extracción completa de servicios y sustitución gradual de relojes en pruebas |
| 81–90. Pruebas | Pruebas de regresión del motor y `UiChecks` incluido en CI | Ensayos reales de reconexión, cancelación combinada y larga duración |
| 91–100. Compilación | SDK fijado, referencia WPF innecesaria retirada, hash incremental en descargas y manifiesto de compilación con hash y commit | Ensayo de instalación interrumpida y comparación completa de las opciones de compresión |

La revisión no modifica HTML, CSS, JavaScript, imágenes ni recursos visuales.
