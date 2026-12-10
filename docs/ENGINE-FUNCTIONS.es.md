# Funciones del motor de ETS2 Discord Presence

La app aplica automáticamente las mejoras de telemetría y Discord. Los controles nuevos están disponibles en el ejecutable mediante `--engine`.

## Comandos

Desde la carpeta del ejecutable, este ejemplo guarda un informe anónimo en el directorio actual.

```powershell
$exe = (Resolve-Path .\ETS2DiscordPresence.exe).Path
$run = Start-Process -FilePath $exe -ArgumentList '--engine diagnostics --output diagnostico.json' -Wait -PassThru
$run.ExitCode
```

Rodea las rutas con espacios con comillas en `-ArgumentList`. Coloca `--output archivo.json` al final para guardar el resultado. El código de salida es `0` al completar la operación, `1` si falla y `2` si el comando o los argumentos son inválidos.

| Después de `--engine` | Operación |
| --- | --- |
| `configure motor.json` | Carga las opciones del motor del conductor activo. Ejecuta el comando con la app cerrada. |
| `diagnostics` | Comprueba el juego, el complemento, Discord y los permisos de escritura. El informe omite rutas, nombres de usuario, historial y claves de OBS. |
| `repair-reader` | Localiza ETS2, guarda el lector anterior en `.previous` y verifica la copia instalada. Cierra ETS2 y la app primero. |
| `pause-next-job` | Pausa la publicación hasta un nuevo encargo de carga. Requiere la app abierta. |
| `save-clip 120` | Guarda hasta los últimos 120 segundos disponibles en `recordings`. Requiere la app abierta y un búfer de al menos 120 segundos. |
| `mark "Repostaje de prueba"` | Añade una nota de hasta 100 caracteres durante una grabación activa. |
| `journal-export viajes.json` | Exporta el diario con métricas, notas y referencias a las grabaciones. |
| `journal-import viajes.json` | Incorpora viajes terminados y combina notas, etiquetas y favoritos. Cierra la app primero. |
| `journal-stats 2026-01-12 2026-01-18` | Compara el rango inclusivo en hora local con el periodo anterior de igual duración. |
| `recording-trim origen.jsonl.gz tramo.jsonl.gz 1000 20000` | Extrae un tramo. Los límites se expresan en milisegundos. |
| `recording-geojson origen.jsonl.gz trayecto.geojson` | Exporta tramos continuos con la proyección aproximada del mapa base. |
| `recording-anonymize origen.jsonl.gz anonima.jsonl.gz` | Conserva la línea de tiempo y omite coordenadas, nombres y notas. |
| `backup-restore archivo.ets2backup trips` | Restaura una categoría y guarda una copia previa. También acepta `settings`, `catalog` o `recording`. Cierra la app primero. |
| `status` | Consulta el estado autorizado del motor. Requiere la app abierta y `LocalReadApi` activado. |

Guarda los resultados JSON fuera de la carpeta de datos. El diario exportado conserva los nombres de los archivos de grabación. Copia también los archivos si necesitas reproducirlos en la otra instalación.

## Opciones del conductor activo

`configure` reemplaza el bloque de opciones del motor de ese conductor. Las opciones omitidas toman sus valores predeterminados. Este ejemplo activa el búfer, añade contexto a las grabaciones automáticas y habilita una consulta local limitada.

```json
{
  "BufferSeconds": 180,
  "RecordOnPickup": true,
  "RecordingLeadSeconds": 20,
  "RecordingTailSeconds": 15,
  "SessionReports": true,
  "ObsShareProgress": true,
  "ObsShareFuel": true,
  "LocalReadApi": true
}
```

- `RecordOnPickup` y los márgenes usan el ajuste de grabación automática del programa. El búfer tiene un máximo de 15 minutos y el margen posterior tiene un máximo de 120 segundos.
- `LogJourneys` controla el diario. `KeepJournalLocations` controla si se guardan ciudades, empresas y países en nuevos viajes. Las grabaciones se gestionan por separado.
- `JourneyRules` acepta `delivery`, `coach` y `free`. Cada objeto puede desactivar `Enabled`, `Cargo`, `Route`, `Location` o `Distance` para ese tipo de viaje. `DescribeActivity` controla los mensajes automáticos de recogida, descanso, repostaje y transporte. Las plantillas admiten `{origin_company}`, `{destination_company}` y `{trailer_type}`.
- `ObsShareRoute` y `ObsShareDistance` permiten configurar qué se comparte con OBS. `ObsShareProgress`, `ObsShareFuel` y `ObsShareEta` habilitan campos adicionales en la ruta protegida `/state`.
- `LocalReadApi` habilita el estado base. `LocalReadRoute`, `LocalReadSpeed` y `LocalReadFuel` habilitan campos adicionales. El canal `ETS2DiscordPresence.Status.v1` es de solo lectura y requiere el mismo usuario de Windows. Los mensajes usan cuatro bytes de longitud little-endian seguidos de JSON UTF-8. La petición es `{"Action":"status"}` y el límite de mensaje es 8192 bytes.
- `FavoriteRetentionDays` y `RecoveredRetentionDays` ajustan políticas distintas. Cero conserva esa categoría. Los archivos que podrían contener una captura interrumpida se conservan por defecto.
- `SessionReports` guarda un JSON en `sessions` cuando la app detecta que ETS2 se cerró y hubo muestras durante la sesión.

## Cobertura de las 50 mejoras

| Puntos | Implementación |
| --- | --- |
| 1–5 | Actividades por fase, temporizador basado en el inicio guardado, reenvío al reconectar, velocidad y distancia condicionadas a muestras recientes, destino oculto en modo streaming. |
| 6–10 | Pausa hasta el siguiente encargo, privacidad independiente, variables de empresas y remolque, reglas por tipo de viaje y limpieza de actividad al reconectar. |
| 11–15 | Etapas, tiempos en marcha y detenido, minutos del juego observados en ferry o tren, detección de saltos y diferencias de distancia ante recálculos del GPS. |
| 16–20 | Consumo con calidad de medición, niveles antes y después de repostar, desgaste y multas, puntualidad confirmada y prevista, registro libre conservado al aceptar carga si está habilitado. |
| 21–25 | Recuperación del viaje, deduplicación, ingresos por km, rutas por fechas y países visitados, de paso o con entrega. |
| 26–30 | Kilometraje por modelo, entregas por empresa y ciudad de destino, comparación entre periodos, exportación JSON e importación con combinación de notas. |
| 31–35 | Búfer de grabación, inicio por recogida, margen antes y después, eventos de repostaje, transporte, frontera y recálculo, marcadores manuales. |
| 36–40 | Recorte, GeoJSON, anonimización, retención y resumen local al cierre. |
| 41–45 | Detección de bibliotecas de Steam, reparación del lector con copia y SHA-256, diagnóstico por componente, preferencias por conductor y copias programadas cuando cambia el contenido. |
| 46–50 | Restauración parcial, permisos explícitos en OBS, canal local de solo lectura, diagnóstico anónimo y actualización con comprobación previa y reversión si falla el arranque. |

## Alcance de las mediciones

Se recupera el viaje cuando el lector vuelve a identificar el encargo. Un cierre inesperado puede perder las muestras posteriores al último guardado. Si la primera muestra tras reiniciar llega después de terminar el encargo, puede faltar el evento necesario para confirmar la entrega.

El diario suma el salto del reloj del juego cuando coincide con la señal de ferry o tren y se reciben muestras suficientes. La carga, el desgaste, las multas y las empresas dependen de los campos entregados por el complemento. La puntualidad registrada usa el evento de entrega y su plazo. La hora prevista sigue siendo una estimación. [Estructura del complemento RenCloud V.1.12.1](https://github.com/RenCloud/scs-sdk-plugin/blob/V.1.12.1/scs-telemetry/inc/scs-telemetry-common.hpp)

El GeoJSON usa la proyección del mapa base de ETS2. Las diferencias de escala y los mapas modificados pueden afectar la correspondencia con el mapa real. [Parámetros del mapa](https://github.com/truckermudgeon/maps/blob/main/packages/libs/map/projections.ts) · [Formato GeoJSON](https://www.rfc-editor.org/rfc/rfc7946)
