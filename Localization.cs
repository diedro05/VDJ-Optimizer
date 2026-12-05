using System;
using System.Collections.Generic;

namespace VirtualDJPerformanceOptimizer
{
    public static class Localization
    {
        public static string CurrentLang { get; private set; } = "es";
        public static bool IsEnglish => string.Equals(CurrentLang, "en", StringComparison.OrdinalIgnoreCase);

        public static void SetLanguage(string? lang)
        {
            CurrentLang = string.Equals(lang, "en", StringComparison.OrdinalIgnoreCase) ? "en" : "es";
        }

        public static string ToggleLanguage()
        {
            CurrentLang = IsEnglish ? "es" : "en";
            return CurrentLang;
        }

        public static string T(string key)
        {
            var dict = IsEnglish ? En : Es;
            if (dict.TryGetValue(key, out string? val))
                return val;
            if (Es.TryGetValue(key, out string? fallback))
                return fallback;
            return key;
        }

        public static string TF(string key, params object[] args)
        {
            try
            {
                return string.Format(T(key), args);
            }
            catch
            {
                return T(key);
            }
        }

        public static string LocalizeProfileName(string internalName)
        {
            if (!IsEnglish) return internalName;
            return internalName switch
            {
                "En Vivo / Cero Picos" => "Live / Zero Spikes",
                "Equilibrado / Stream" => "Balanced / Stream",
                "Preparación Batch" => "Batch Preparation",
                "Calidad Máxima" => "Maximum Quality",
                "Mi Perfil Personalizado" => "My Custom Profile",
                "Configuración Personalizada" => "Custom Configuration",
                _ => internalName
            };
        }

        private static readonly Dictionary<string, string> Es = new()
        {
            // App & Tray
            ["AlreadyRunningMsg"] = "VDJ Optimizer ya está abierto o ejecutándose en la bandeja del sistema (junto al reloj de Windows).",
            ["AlreadyRunningTitle"] = "Optimizador ya activo",
            ["TrayOpen"] = "Abrir VDJ Optimizer",
            ["TrayApplyNow"] = "Aplicar CPU/Prioridad ahora a VirtualDJ",
            ["TrayLaunchVdj"] = "Iniciar VirtualDJ Optimizado",
            ["TrayExit"] = "Salir por completo",
            ["TrayVdjNotOpen"] = "VirtualDJ no está abierto actualmente.",
            ["TrayActiveBalloon"] = "Vigilante activo ({0} hilos / {1}).",
            ["TrayBgTitle"] = "Vigilante activo en segundo plano",
            ["TrayBgBody"] = "Seguirá aplicando tus hilos y prioridad cada vez que abras VirtualDJ. Clic derecho en el icono para salir.",
            ["TrayMinBody"] = "Minimizado en la bandeja del sistema. Haz doble clic en el icono para volver a abrir.",

            // Header
            ["BtnChangePath"] = "Cambiar ruta",
            ["BtnRestartVdj"] = "▶ Iniciar / Reiniciar VDJ",
            ["BtnStatus"] = "↻ Estado",
            ["BtnCheckUpdates"] = "🔄 Buscar actualizaciones",
            ["BtnCheckingUpdates"] = "⏳ Buscando...",
            ["BtnTray"] = "🗕 Bandeja",
            ["TipTray"] = "Minimizar a la bandeja del sistema",
            ["TipLanguage"] = "Cambiar idioma de la interfaz (Español / English)",
            ["VdjRunningBadge"] = "• VirtualDJ abierto (PID {0}) — Cierra VDJ antes de guardar XML",
            ["VdjClosedBadge"] = "• VirtualDJ cerrado (Listo para guardar)",
            ["RecommendedBadge"] = "Recomendado: {0}",

            // Hardware cards
            ["CardCpuTitle"] = "PROCESADOR (CPU)",
            ["CardGpuTitle"] = "GRÁFICOS (GPU)",
            ["CardRamTitle"] = "MEMORIA RAM",
            ["CardDiskTitle"] = "ALMACENAMIENTO",
            ["CpuInfoFmt"] = "{0} ({1} núcleos / {2} hilos)",
            ["RamInfoFmt"] = "{0:0.0} GB totales ({1:0.0} GB disponibles)",
            ["DiskInfoFmt"] = "Unidad {0} — {1:0} GB libres",
            ["BtnUseRecommended"] = "Usar Recomendado",
            ["BtnRecommendedInUse"] = "✓ Recomendado en uso",

            // Profiles section
            ["SecProfilesTitle"] = "PERFILES DE RENDIMIENTO",
            ["BadgeCustom"] = "PERSONALIZADO",
            ["LblSelectedProfile"] = "Perfil seleccionado:",
            ["ProfileLive"] = "En Vivo / Cero Picos",
            ["ProfileBalanced"] = "Equilibrado / Stream",
            ["ProfileBatch"] = "Preparación Batch",
            ["ProfileMax"] = "Calidad Máxima",
            ["ProfileMyCustom"] = "Mi Perfil Personalizado",
            ["ProfileCustom"] = "Configuración Personalizada",
            ["SyncSaved"] = "Guardado en XML",
            ["SyncUnsaved"] = "Sin guardar",
            ["TipSyncBadge"] = "Guardado en XML: lo que ves en pantalla ya está escrito en settings.xml. Sin guardar: hay cambios solo en pantalla; usa Guardar Cambios abajo.",
            ["BadgeRecommendedCard"] = "RECOMENDADO",
            ["BadgeActiveCard"] = "PERFIL ACTIVO",
            ["BtnSelectLive"] = "Seleccionar En Vivo",
            ["BtnSelectBalanced"] = "Seleccionar Equilibrado",
            ["BtnSelectBatch"] = "Seleccionar Batch",
            ["BtnSelectMax"] = "Seleccionar Calidad Máx.",
            ["SubLiveFmt"] = "{0}/{1} hilos (25%) • Audio Alta",
            ["SubBalancedFmt"] = "{0}/{1} hilos (50%) • Normal",
            ["SubBatchFmt"] = "{0}/{1} hilos (75%) • Fondo",
            ["SubMaxFmt"] = "{0}/{1} hilos (100%) • High Power",
            ["DescLive"] = "Mezcla en vivo sin cortes. Stems solo en pistas preparadas, prioridad reducida en segundo plano y sin descargas.",
            ["DescBalanced"] = "Ideal para mezclar con Stems bajo demanda mientras usas OBS, grabación o navegador sin saturar el procesador.",
            ["DescBatch"] = "Para analizar carpetas grandes o precalcular y guardar Stems antes de un evento sin congelar Windows.",
            ["DescMax"] = "Estudio con GPU dedicada y buena refrigeración. Stems continuos sin límites, Key Lock 4, Scratch 32 y 60 FPS.",
            ["HintCustomProfile"] = "Tu configuración actual no coincide con ningún perfil predefinido (Personalizada). Usa '★ Guardar Mi Perfil' si quieres conservarla para cargarla después.",
            ["HintActiveProfile"] = "Perfil activo: {0}. Si cambias cualquier parámetro pasará a Personalizada.",

            // CPU & Automation
            ["SecCpuTitle"] = "AFINIDAD DE CPU, PRIORIDAD DE PROCESO Y AUTOMATIZACIÓN",
            ["LblThreads"] = "Hilos / CPUs lógicas asignadas:",
            ["TipThreads"] = "Cuántos hilos lógicos del procesador puede usar VirtualDJ. Menos hilos dejan margen a OBS y a Windows y reducen picos; más hilos ayudan en tareas pesadas como Stems o análisis.",
            ["ThreadsItemFmt"] = "{0} hilos (~{1}% del CPU)",
            ["LblPriority"] = "Prioridad proceso Windows:",
            ["TipPriority"] = "Prioridad del proceso en Windows. AboveNormal protege el audio sin ahogar al resto del sistema. High puede dejar sin recursos a OBS u otras apps y causar cortes en ellas.",
            ["PrioAboveNormal"] = "AboveNormal — Alta (protege el audio)",
            ["PrioNormal"] = "Normal — Estándar de Windows",
            ["PrioBelowNormal"] = "BelowNormal — Segundo plano / Batch",
            ["PrioHigh"] = "High — Máxima (solo sin OBS ni apps pesadas)",
            ["LblVdjExe"] = "Ruta ejecutable virtualdj.exe:",
            ["BtnSaveMyProfile"] = "★ Guardar Mi Perfil",
            ["BtnLoadMyProfile"] = "Cargar Mi Perfil",
            ["LblAutoOptions"] = "OPCIONES AUTOMÁTICAS",
            ["ChkAutoWatch"] = "Vigilante automático en bandeja (aplica CPU y prioridad al abrir VirtualDJ)",
            ["ChkStartWin"] = "Iniciar con Windows minimizado en bandeja",
            ["LblActions"] = "ACCIONES",
            ["BtnApplyCpuNow"] = "⚡ Aplicar CPU Ahora",
            ["TipApplyCpuNow"] = "Aplica los hilos y la prioridad a VirtualDJ si ya está abierto, sin tocar settings.xml.",
            ["BtnCreateShortcut"] = "🖥 Crear Acceso Directo en Escritorio",
            ["TipCreateShortcut"] = "Crea un acceso directo que abre VirtualDJ ya con tus hilos y prioridad.",

            // XML section
            ["SecXmlTitle"] = "PARÁMETROS DE SETTINGS.XML (MOTOR DE AUDIO, STEMS E INTERFAZ)",
            ["CardStemsTitle"] = "Motor de Stems y Procesamiento DSP",
            ["LblStemsRealtime"] = "Separación de Stems en tiempo real (stemsRealtimeSeparation):",
            ["TipStemsRealtime"] = "Cuándo separa VirtualDJ los Stems. 'Prepared' solo usa pistas ya preparadas (sin carga extra en vivo). 'Automatic' separa bajo demanda y puede subir el uso de CPU/GPU en plena mezcla. 'Disabled' desactiva los Stems.",
            ["StemsRtPrepared"] = "Prepared (Solo pistas preparadas — Cero picos)",
            ["StemsRtAuto"] = "Automatic (Tiempo real bajo demanda)",
            ["StemsRtDisabled"] = "Disabled (Desactivado)",
            ["LblStemsGpu"] = "Aceleración GPU (stemsGPU):",
            ["TipStemsGpu"] = "Si los Stems se calculan con la GPU. 'Disabled' fuerza solo CPU: más carga de procesador, pero evita problemas con el driver de video.",
            ["StemsGpuAuto"] = "Automatic (GPU auto)",
            ["StemsGpuDisabled"] = "Disabled (Solo CPU)",
            ["LblStemsSaved"] = "Guardar Stems (stemsSavedStems):",
            ["TipStemsSaved"] = "Cuándo se guardan en disco los Stems ya calculados. 'Automatic' guarda cada pista procesada (ocupa espacio y escribe en disco); 'Manual' solo cuando tú lo pides.",
            ["StemsSavedManual"] = "Manual (Evita picos en disco)",
            ["StemsSavedAuto"] = "Automatic (Guarda en disco)",
            ["StemsSavedDisabled"] = "Disabled (No guardar)",
            ["LblStemsFix"] = "Mitigación al preparar Stems (stemsFix):",
            ["TipStemsFix"] = "Mitigaciones si preparar Stems satura el equipo: no usar GPU, bajar la prioridad del cálculo o prepararlos con menor calidad. Reducen picos a costa de velocidad o calidad.",
            ["LblPitchQuality"] = "Pitch / Key Lock (pitchQuality):",
            ["TipPitchQuality"] = "Calidad del algoritmo de Key Lock / pitch. Valores altos suenan mejor pero usan más CPU; si notas cortes de audio, prueba bajarlo.",
            ["Pitch1"] = "1 — Ligero (Mínimo CPU)",
            ["Pitch2"] = "2 — Equilibrado",
            ["Pitch3"] = "3 — Alto",
            ["Pitch4"] = "4 — Máxima fidelidad",
            ["LblScratchQuality"] = "Filtro Scratch (scratchFilterQuality):",
            ["TipScratchQuality"] = "Precisión del filtro al hacer scratch. 32 es el más preciso y el que más CPU consume.",
            ["Scratch14"] = "14 — Estándar ligero",
            ["Scratch20"] = "20 — Medio",
            ["Scratch32"] = "32 — Máxima precisión",
            ["ChkUltraLatency"] = "Latencia ultra baja agresiva (ultraLatency)",
            ["TipUltraLatency"] = "Modo agresivo de latencia mínima. Puede provocar cortes o 'clicks' si el equipo o la tarjeta de audio no lo aguantan. Actívalo solo si lo probaste antes de una sesión importante.",

            ["CardTrackTitle"] = "Carga de Pistas, Interfaz y Librería",
            ["LblSongLoadPrio"] = "Prioridad de hilo al cargar canciones (songLoadPriority):",
            ["TipSongLoadPrio"] = "Prioridad del hilo que carga las canciones. 'Idle' evita picos mientras mezclas, pero las pistas pueden tardar más en cargar.",
            ["SongLoadIdle"] = "Idle — Mínima (Solo en reposo — Cero picos)",
            ["SongLoadLow"] = "Low — Baja",
            ["SongLoadNormal"] = "Normal — Estándar",
            ["SongLoadHigh"] = "High — Alta",
            ["LblPreloadMin"] = "Límite precarga RAM (min):",
            ["TipPreloadMin"] = "Duración máxima (en minutos) de las pistas que se precargan en RAM. Valores altos consumen más memoria.",
            ["LblStemLenMin"] = "Límite longitud Stems (min):",
            ["TipStemLenMin"] = "Duración máxima (en minutos) de las pistas a las que se les calculan Stems. Las más largas tardan más y consumen más recursos.",
            ["LblSkinGpu"] = "GPU de interfaz (skinUseLowPowerGPU):",
            ["TipSkinGpu"] = "Modo de GPU que usa la interfaz. 'Low Power' ahorra calor; 'High Power' da máxima fluidez y conviene con GPU dedicada.",
            ["SkinGpuLow"] = "Low Power (Ahorro térmico)",
            ["SkinGpuAuto"] = "Automatic",
            ["SkinGpuHigh"] = "High Power (Máxima fluidez)",
            ["LblSkinFps"] = "FPS de interfaz (skinFPS):",
            ["TipSkinFps"] = "Cuadros por segundo de la interfaz. Más FPS se ve más fluido pero usa más GPU/CPU.",
            ["SkinFps30"] = "30 FPS (Estable)",
            ["SkinFps60"] = "60 FPS (Fluido)",
            ["SkinFps144"] = "144 FPS",
            ["LblCoverDownload"] = "Descarga automática de carátulas (coverDownload):",
            ["TipCoverDownload"] = "Descarga automática de carátulas desde internet. Desactivarlo evita actividad extra de red y disco durante la sesión.",
            ["CoverNo"] = "no — Desactivado (Evita picos en disco/red)",
            ["CoverYes"] = "yes — Activado",
            ["ChkGetTagsAuto"] = "Leer metadatos/tags automáticamente al navegar (getTagsAuto)",
            ["TipGetTagsAuto"] = "Lee los metadatos de las canciones al navegar por carpetas. Es útil, pero genera lectura de disco mientras navegas.",
            ["ChkAnalyzeOnView"] = "Analizar canciones automáticamente al ver carpeta (analyzeSongsOnView)",
            ["TipAnalyzeOnView"] = "Analiza las canciones al mostrar una carpeta. Puede causar carga de CPU y disco al navegar; mejor activarlo fuera de una sesión en vivo.",
            ["ChkFasterStartup"] = "Inicio rápido experimental (experimentalFasterStartup)",
            ["TipFasterStartup"] = "Opción experimental de VirtualDJ para que arranque más rápido.",

            // Diff & Footer
            ["DiffNone"] = "Vista previa de cambios: ninguno pendiente",
            ["DiffPendingFmt"] = "Vista previa de cambios: {0} pendiente(s) respecto al último guardado",
            ["BtnReloadXml"] = "↻ Recargar XML",
            ["TipReloadXml"] = "Descarta los cambios en pantalla y vuelve a leer settings.xml.",
            ["BtnRestoreBackup"] = "Restaurar respaldo...",
            ["TipRestoreBackup"] = "Reemplaza settings.xml con un respaldo anterior. Pide confirmación antes de hacerlo.",
            ["DirtyAllSaved"] = "Todo guardado",
            ["DirtyOne"] = "1 cambio sin guardar",
            ["DirtyManyFmt"] = "{0} cambios sin guardar",
            ["StatusReady"] = "Listo.",
            ["BtnSaveChanges"] = "Guardar Cambios",
            ["BtnSaveAndLaunch"] = "Guardar e Iniciar VDJ",

            // Messages & Dialogs
            ["ErrInvalidBoth"] = "Valores inválidos en Límite precarga RAM y Límite longitud Stems (usa números enteros entre 1 y 240).",
            ["ErrInvalidPreload"] = "Valor inválido en Límite precarga RAM (usa un número entero entre 1 y 240).",
            ["ErrInvalidStemLen"] = "Valor inválido en Límite longitud Stems (usa un número entero entre 1 y 240).",
            ["ErrFixNumeric"] = "Corrige los campos numéricos antes de guardar.",
            ["ErrFixNumericLaunch"] = "Corrige los campos numéricos antes de guardar e iniciar.",
            ["StatusPendingSaved"] = "VirtualDJ cerrado: cambios guardados automáticamente en settings.xml (Respaldo: {0}).",
            ["StatusPendingSaveErr"] = "Error al guardar settings.xml tras cerrar VirtualDJ: {0}",
            ["StatusProfileSelected"] = "Perfil '{0}' seleccionado. Pulsa 'Guardar Cambios' para aplicarlo.",
            ["StatusCustomLoaded"] = "Perfil 'Mi Perfil Personalizado' cargado. Pulsa 'Guardar Cambios' para aplicarlo.",
            ["StatusNoCustom"] = "Aún no tienes un perfil personalizado guardado.",
            ["StatusCustomSaved"] = "Perfil personalizado guardado correctamente.",
            ["StatusAutoWatchOn"] = "Vigilante automático ACTIVADO: aplicará CPU y prioridad cada vez que abras VirtualDJ.",
            ["StatusAutoWatchOff"] = "Vigilante automático desactivado.",
            ["StatusStartWinOn"] = "Configurado: iniciará automáticamente con Windows minimizado en la bandeja del sistema.",
            ["StatusStartWinOff"] = "Inicio automático con Windows desactivado.",
            ["StatusShortcutCreated"] = "Acceso directo creado en el Escritorio: {0}",
            ["ShortcutBoxBody"] = "Se creó el acceso directo 'VirtualDJ (Optimizado)' en tu Escritorio.\n\nCuando lo uses, abrirá VirtualDJ con tus hilos y prioridad configurados y cerrará el optimizador automáticamente.",
            ["ShortcutBoxTitle"] = "Acceso directo listo",
            ["ShortcutErrBody"] = "No se pudo crear el acceso directo: {0}",
            ["VdjRunningQueueMsg"] = "VirtualDJ está abierto actualmente. Si escribes settings.xml ahora, VirtualDJ puede sobrescribirlo al cerrarse.\n\n¿Quieres dejar el guardado pendiente para que se aplique automáticamente en cuanto cierres VirtualDJ?",
            ["VdjRunningTitle"] = "VirtualDJ en ejecución",
            ["ConfirmCloseVdjMsg"] = "VirtualDJ está abierto y se cerrará para continuar (primero se intentará un cierre limpio). Si estás en medio de una sesión, se interrumpirá la reproducción.\n\n¿Cerrar VirtualDJ ahora?",
            ["ReloadConfirmMsg"] = "Tienes cambios sin guardar. Si recargas el XML se descartarán.\n\n¿Descartar cambios y recargar?",
            ["ReloadConfirmTitle"] = "Recargar XML",
            ["StatusReloaded"] = "Parámetros recargados desde settings.xml.",
            ["StatusRefreshed"] = "Estado actualizado.",

            // Updater
            ["UpdChecking"] = "Buscando actualizaciones en GitHub...",
            ["UpdUpToDate"] = "Ya tienes la última versión instalada (v{0}).",
            ["UpdUpToDateTitle"] = "Sin actualizaciones",
            ["UpdErrorTitle"] = "Error al buscar actualizaciones",
            ["UpdErrorFmt"] = "No se pudo comprobar actualizaciones: {0}",
            ["UpdAvailableTitle"] = "Actualización disponible — v{0}",
            ["UpdAvailableBody"] = "Hay una nueva versión disponible en GitHub.\n\n• Versión actual: v{0}\n• Nueva versión: v{1}\n\nNovedades:\n{2}\n\n¿Deseas descargar e instalar esta actualización ahora?",
            ["UpdDownloadingFmt"] = "Descargando actualización v{0}... {1}%",
            ["UpdInstalling"] = "Instalando actualización y reiniciando VDJ Optimizer...",
            ["UpdInstallErrFmt"] = "No se pudo instalar la actualización: {0}",
            ["UpdDevModeMsg"] = "Estás ejecutando desde código fuente (dotnet run). Para probar la auto-actualización, compila el .exe con compilar_exe.bat y ejecútalo.",
            ["UpdOpenedBrowser"] = "Se abrió la página de descarga en tu navegador."
        };

        private static readonly Dictionary<string, string> En = new()
        {
            // App & Tray
            ["AlreadyRunningMsg"] = "VDJ Optimizer is already open or running in the system tray (next to the Windows clock).",
            ["AlreadyRunningTitle"] = "Optimizer Already Running",
            ["TrayOpen"] = "Open VDJ Optimizer",
            ["TrayApplyNow"] = "Apply CPU/Priority now to VirtualDJ",
            ["TrayLaunchVdj"] = "Launch Optimized VirtualDJ",
            ["TrayExit"] = "Exit completely",
            ["TrayVdjNotOpen"] = "VirtualDJ is not currently running.",
            ["TrayActiveBalloon"] = "Watcher active ({0} threads / {1}).",
            ["TrayBgTitle"] = "Background Watcher Active",
            ["TrayBgBody"] = "Will keep applying your CPU threads and priority whenever you open VirtualDJ. Right-click the tray icon to exit.",
            ["TrayMinBody"] = "Minimized to the system tray. Double-click the icon to reopen.",

            // Header
            ["BtnChangePath"] = "Change path",
            ["BtnRestartVdj"] = "▶ Start / Restart VDJ",
            ["BtnStatus"] = "↻ Status",
            ["BtnCheckUpdates"] = "🔄 Check Updates",
            ["BtnCheckingUpdates"] = "⏳ Checking...",
            ["BtnTray"] = "🗕 Tray",
            ["TipTray"] = "Minimize to system tray",
            ["TipLanguage"] = "Switch interface language (Español / English)",
            ["VdjRunningBadge"] = "• VirtualDJ running (PID {0}) — Close VDJ before saving XML",
            ["VdjClosedBadge"] = "• VirtualDJ closed (Ready to save)",
            ["RecommendedBadge"] = "Recommended: {0}",

            // Hardware cards
            ["CardCpuTitle"] = "PROCESSOR (CPU)",
            ["CardGpuTitle"] = "GRAPHICS (GPU)",
            ["CardRamTitle"] = "RAM MEMORY",
            ["CardDiskTitle"] = "STORAGE",
            ["CpuInfoFmt"] = "{0} ({1} cores / {2} threads)",
            ["RamInfoFmt"] = "{0:0.0} GB total ({1:0.0} GB available)",
            ["DiskInfoFmt"] = "Drive {0} — {1:0} GB free",
            ["BtnUseRecommended"] = "Use Recommended",
            ["BtnRecommendedInUse"] = "✓ Recommended in use",

            // Profiles section
            ["SecProfilesTitle"] = "PERFORMANCE PROFILES",
            ["BadgeCustom"] = "CUSTOM",
            ["LblSelectedProfile"] = "Selected profile:",
            ["ProfileLive"] = "Live / Zero Spikes",
            ["ProfileBalanced"] = "Balanced / Stream",
            ["ProfileBatch"] = "Batch Preparation",
            ["ProfileMax"] = "Maximum Quality",
            ["ProfileMyCustom"] = "My Custom Profile",
            ["ProfileCustom"] = "Custom Configuration",
            ["SyncSaved"] = "Saved in XML",
            ["SyncUnsaved"] = "Unsaved",
            ["TipSyncBadge"] = "Saved in XML: current values match settings.xml. Unsaved: changes are only on screen; click Save Changes below.",
            ["BadgeRecommendedCard"] = "RECOMMENDED",
            ["BadgeActiveCard"] = "ACTIVE PROFILE",
            ["BtnSelectLive"] = "Select Live",
            ["BtnSelectBalanced"] = "Select Balanced",
            ["BtnSelectBatch"] = "Select Batch",
            ["BtnSelectMax"] = "Select Max Quality",
            ["SubLiveFmt"] = "{0}/{1} threads (25%) • High Audio",
            ["SubBalancedFmt"] = "{0}/{1} threads (50%) • Normal",
            ["SubBatchFmt"] = "{0}/{1} threads (75%) • Background",
            ["SubMaxFmt"] = "{0}/{1} threads (100%) • High Power",
            ["DescLive"] = "Drop-free live mixing. Stems only on pre-prepared tracks, low background priority, and zero network downloads.",
            ["DescBalanced"] = "Ideal for mixing with on-demand Stems while running OBS, recording, or a browser without saturating your CPU.",
            ["DescBatch"] = "For analyzing large folders or pre-computing and saving Stems before a gig without freezing Windows.",
            ["DescMax"] = "Studio setup with dedicated GPU and strong cooling. Unlimited real-time Stems, Key Lock 4, Scratch 32, and 60 FPS.",
            ["HintCustomProfile"] = "Your current settings don't match a built-in preset (Custom). Click '★ Save My Profile' to keep it for later.",
            ["HintActiveProfile"] = "Active profile: {0}. Changing any setting will switch to Custom.",

            // CPU & Automation
            ["SecCpuTitle"] = "CPU AFFINITY, PROCESS PRIORITY & AUTOMATION",
            ["LblThreads"] = "Assigned logical threads / CPUs:",
            ["TipThreads"] = "How many logical CPU threads VirtualDJ can use. Fewer threads leave headroom for OBS and Windows to prevent spikes; more threads speed up heavy Stems or analysis.",
            ["ThreadsItemFmt"] = "{0} threads (~{1}% of CPU)",
            ["LblPriority"] = "Windows process priority:",
            ["TipPriority"] = "Windows process priority. AboveNormal protects audio without starving the rest of the system. High can starve OBS or other apps.",
            ["PrioAboveNormal"] = "AboveNormal — High (protects audio)",
            ["PrioNormal"] = "Normal — Windows standard",
            ["PrioBelowNormal"] = "BelowNormal — Background / Batch",
            ["PrioHigh"] = "High — Maximum (only without OBS/heavy apps)",
            ["LblVdjExe"] = "virtualdj.exe executable path:",
            ["BtnSaveMyProfile"] = "★ Save My Profile",
            ["BtnLoadMyProfile"] = "Load My Profile",
            ["LblAutoOptions"] = "AUTOMATIC OPTIONS",
            ["ChkAutoWatch"] = "Automatic tray watcher (applies CPU and priority whenever VirtualDJ opens)",
            ["ChkStartWin"] = "Start with Windows minimized to system tray",
            ["LblActions"] = "ACTIONS",
            ["BtnApplyCpuNow"] = "⚡ Apply CPU Now",
            ["TipApplyCpuNow"] = "Applies CPU threads and priority to VirtualDJ if currently running, without modifying settings.xml.",
            ["BtnCreateShortcut"] = "🖥 Create Desktop Shortcut",
            ["TipCreateShortcut"] = "Creates a desktop shortcut that launches VirtualDJ directly with your configured CPU threads and priority.",

            // XML section
            ["SecXmlTitle"] = "SETTINGS.XML PARAMETERS (AUDIO ENGINE, STEMS & INTERFACE)",
            ["CardStemsTitle"] = "Stems Engine & DSP Processing",
            ["LblStemsRealtime"] = "Real-time Stems separation (stemsRealtimeSeparation):",
            ["TipStemsRealtime"] = "When VirtualDJ separates Stems. 'Prepared' only uses pre-computed tracks (zero live spikes). 'Automatic' separates on demand and increases CPU/GPU load. 'Disabled' turns Stems off.",
            ["StemsRtPrepared"] = "Prepared (Pre-prepared tracks only — Zero spikes)",
            ["StemsRtAuto"] = "Automatic (Real-time on demand)",
            ["StemsRtDisabled"] = "Disabled",
            ["LblStemsGpu"] = "GPU acceleration (stemsGPU):",
            ["TipStemsGpu"] = "Whether Stems are computed on the GPU. 'Disabled' forces CPU-only: higher CPU usage, but avoids GPU driver issues.",
            ["StemsGpuAuto"] = "Automatic (Auto GPU)",
            ["StemsGpuDisabled"] = "Disabled (CPU only)",
            ["LblStemsSaved"] = "Save Stems (stemsSavedStems):",
            ["TipStemsSaved"] = "When computed Stems are saved to disk. 'Automatic' writes every processed track to disk; 'Manual' saves only when requested.",
            ["StemsSavedManual"] = "Manual (Avoids disk I/O spikes)",
            ["StemsSavedAuto"] = "Automatic (Save to disk)",
            ["StemsSavedDisabled"] = "Disabled (Do not save)",
            ["LblStemsFix"] = "Stems preparation mitigation (stemsFix):",
            ["TipStemsFix"] = "Mitigations if Stems preparation overloads your PC: skip GPU, lower worker priority, or prepare with reduced quality.",
            ["LblPitchQuality"] = "Pitch / Key Lock (pitchQuality):",
            ["TipPitchQuality"] = "Key Lock / pitch algorithm quality. Higher values sound cleaner but use more CPU; lower it if you hear audio dropouts.",
            ["Pitch1"] = "1 — Light (Minimum CPU)",
            ["Pitch2"] = "2 — Balanced",
            ["Pitch3"] = "3 — High",
            ["Pitch4"] = "4 — Maximum fidelity",
            ["LblScratchQuality"] = "Scratch Filter (scratchFilterQuality):",
            ["TipScratchQuality"] = "Scratch filter precision. 32 is the sharpest and uses the most CPU.",
            ["Scratch14"] = "14 — Light standard",
            ["Scratch20"] = "20 — Medium",
            ["Scratch32"] = "32 — Maximum precision",
            ["ChkUltraLatency"] = "Aggressive ultra-low latency (ultraLatency)",
            ["TipUltraLatency"] = "Aggressive minimum latency mode. May cause audio clicks or dropouts if your hardware cannot sustain it. Test thoroughly before a live gig.",

            ["CardTrackTitle"] = "Track Loading, Interface & Library",
            ["LblSongLoadPrio"] = "Track loading thread priority (songLoadPriority):",
            ["TipSongLoadPrio"] = "Priority of the thread that loads tracks. 'Idle' prevents spikes while mixing, though tracks may take slightly longer to load.",
            ["SongLoadIdle"] = "Idle — Minimum (Idle only — Zero spikes)",
            ["SongLoadLow"] = "Low",
            ["SongLoadNormal"] = "Normal — Standard",
            ["SongLoadHigh"] = "High",
            ["LblPreloadMin"] = "RAM preload limit (min):",
            ["TipPreloadMin"] = "Maximum track duration (in minutes) preloaded into RAM. Higher values use more system memory.",
            ["LblStemLenMin"] = "Stems max length (min):",
            ["TipStemLenMin"] = "Maximum track duration (in minutes) allowed for Stems separation. Longer tracks take more time and resources.",
            ["LblSkinGpu"] = "Interface GPU (skinUseLowPowerGPU):",
            ["TipSkinGpu"] = "GPU mode used by the UI. 'Low Power' reduces heat; 'High Power' gives maximum smoothness on dedicated GPUs.",
            ["SkinGpuLow"] = "Low Power (Thermal saving)",
            ["SkinGpuAuto"] = "Automatic",
            ["SkinGpuHigh"] = "High Power (Maximum smoothness)",
            ["LblSkinFps"] = "Interface FPS (skinFPS):",
            ["TipSkinFps"] = "UI frame rate. Higher FPS looks smoother but uses more GPU/CPU.",
            ["SkinFps30"] = "30 FPS (Stable)",
            ["SkinFps60"] = "60 FPS (Smooth)",
            ["SkinFps144"] = "144 FPS",
            ["LblCoverDownload"] = "Automatic cover art download (coverDownload):",
            ["TipCoverDownload"] = "Automatically downloads album covers from the internet. Disabling prevents background network and disk activity during sets.",
            ["CoverNo"] = "no — Disabled (Prevents disk/network spikes)",
            ["CoverYes"] = "yes — Enabled",
            ["ChkGetTagsAuto"] = "Read metadata/tags automatically while browsing (getTagsAuto)",
            ["TipGetTagsAuto"] = "Reads song tags while scrolling through folders. Convenient, but generates disk reads while browsing.",
            ["ChkAnalyzeOnView"] = "Analyze songs automatically on folder view (analyzeSongsOnView)",
            ["TipAnalyzeOnView"] = "Analyzes tracks automatically when viewing a folder. Can spike CPU and disk; best enabled outside live sets.",
            ["ChkFasterStartup"] = "Experimental faster startup (experimentalFasterStartup)",
            ["TipFasterStartup"] = "Experimental VirtualDJ option for faster application startup.",

            // Diff & Footer
            ["DiffNone"] = "Changes preview: none pending",
            ["DiffPendingFmt"] = "Changes preview: {0} pending compared to last save",
            ["BtnReloadXml"] = "↻ Reload XML",
            ["TipReloadXml"] = "Discards on-screen changes and reloads settings.xml from disk.",
            ["BtnRestoreBackup"] = "Restore backup...",
            ["TipRestoreBackup"] = "Replaces settings.xml with a previous backup. Asks for confirmation first.",
            ["DirtyAllSaved"] = "All saved",
            ["DirtyOne"] = "1 unsaved change",
            ["DirtyManyFmt"] = "{0} unsaved changes",
            ["StatusReady"] = "Ready.",
            ["BtnSaveChanges"] = "Save Changes",
            ["BtnSaveAndLaunch"] = "Save & Launch VDJ",

            // Messages & Dialogs
            ["ErrInvalidBoth"] = "Invalid values in RAM preload limit and Stems max length (enter whole numbers between 1 and 240).",
            ["ErrInvalidPreload"] = "Invalid value in RAM preload limit (enter a whole number between 1 and 240).",
            ["ErrInvalidStemLen"] = "Invalid value in Stems max length (enter a whole number between 1 and 240).",
            ["ErrFixNumeric"] = "Fix the highlighted numeric fields before saving.",
            ["ErrFixNumericLaunch"] = "Fix the highlighted numeric fields before saving and launching.",
            ["StatusPendingSaved"] = "VirtualDJ closed: changes automatically saved to settings.xml (Backup: {0}).",
            ["StatusPendingSaveErr"] = "Error saving settings.xml after VirtualDJ closed: {0}",
            ["StatusProfileSelected"] = "Profile '{0}' selected. Click 'Save Changes' to apply.",
            ["StatusCustomLoaded"] = "'My Custom Profile' loaded. Click 'Save Changes' to apply.",
            ["StatusNoCustom"] = "You don't have a saved custom profile yet.",
            ["StatusCustomSaved"] = "Custom profile saved successfully.",
            ["StatusAutoWatchOn"] = "Automatic watcher ENABLED: will apply CPU and priority every time VirtualDJ opens.",
            ["StatusAutoWatchOff"] = "Automatic watcher disabled.",
            ["StatusStartWinOn"] = "Configured: will start automatically with Windows minimized to the system tray.",
            ["StatusStartWinOff"] = "Start with Windows disabled.",
            ["StatusShortcutCreated"] = "Desktop shortcut created: {0}",
            ["ShortcutBoxBody"] = "Created the 'VirtualDJ (Optimizado)' shortcut on your Desktop.\n\nLaunching it opens VirtualDJ with your configured CPU threads and priority, then exits the optimizer automatically.",
            ["ShortcutBoxTitle"] = "Shortcut Ready",
            ["ShortcutErrBody"] = "Could not create shortcut: {0}",
            ["VdjRunningQueueMsg"] = "VirtualDJ is currently running. Writing settings.xml now may be overwritten when VirtualDJ closes.\n\nWould you like to queue the save so it applies automatically as soon as you close VirtualDJ?",
            ["VdjRunningTitle"] = "VirtualDJ Running",
            ["ConfirmCloseVdjMsg"] = "VirtualDJ is currently running and will be closed to proceed (a clean shutdown will be attempted first). If you are in a live session, playback will stop.\n\nClose VirtualDJ now?",
            ["ReloadConfirmMsg"] = "You have unsaved changes. Reloading the XML will discard them.\n\nDiscard changes and reload?",
            ["ReloadConfirmTitle"] = "Reload XML",
            ["StatusReloaded"] = "Parameters reloaded from settings.xml.",
            ["StatusRefreshed"] = "Status refreshed.",

            // Updater
            ["UpdChecking"] = "Checking GitHub for updates...",
            ["UpdUpToDate"] = "You already have the latest version installed (v{0}).",
            ["UpdUpToDateTitle"] = "Up to Date",
            ["UpdErrorTitle"] = "Update Check Error",
            ["UpdErrorFmt"] = "Could not check for updates: {0}",
            ["UpdAvailableTitle"] = "Update Available — v{0}",
            ["UpdAvailableBody"] = "A new version is available on GitHub.\n\n• Current version: v{0}\n• New version: v{1}\n\nRelease notes:\n{2}\n\nWould you like to download and install this update now?",
            ["UpdDownloadingFmt"] = "Downloading update v{0}... {1}%",
            ["UpdInstalling"] = "Installing update and restarting VDJ Optimizer...",
            ["UpdInstallErrFmt"] = "Could not install update: {0}",
            ["UpdDevModeMsg"] = "You are running from source code (dotnet run). To test self-update, build the .exe with compilar_exe.bat and run it.",
            ["UpdOpenedBrowser"] = "Opened the download page in your browser."
        };
    }
}
