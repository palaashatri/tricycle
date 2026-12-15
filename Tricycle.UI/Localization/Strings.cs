using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace Tricycle.UI.Localization
{
    /// <summary>
    /// A single translatable string.
    /// </summary>
    public sealed class Translation
    {
        public Translation(string key, string english, string french)
        {
            Key = key;
            English = english;
            French = french;
        }

        public string Key { get; }

        public string English { get; }

        public string French { get; }

        public string Get(Language language)
        {
            if ((language == Language.French) && !string.IsNullOrEmpty(French))
            {
                return French;
            }

            return English;
        }
    }

    /// <summary>
    /// Provides the UI's English and French strings.
    /// </summary>
    public static class Strings
    {
        static readonly Translation[] _translations =
        {
            // Common labels
            new Translation("Source", "Source", "Source"),
            new Translation("Hdr", "HDR", "HDR"),
            new Translation("Video", "Video", "Vidéo"),
            new Translation("Audio", "Audio", "Audio"),
            new Translation("Metadata", "Metadata", "Métadonnées"),
            new Translation("Format", "Format", "Format"),
            new Translation("Quality", "Quality", "Qualité"),
            new Translation("Good", "Good", "Bonne"),
            new Translation("Better", "Better", "Meilleure"),
            new Translation("Best", "Best", "Excellente"),
            new Translation("LimitBitrate", "Limit Bitrate", "Limiter le débit"),
            new Translation("Size", "Size", "Taille"),
            new Translation("Crop", "Crop", "Recadrage"),
            new Translation("RemoveBars", "Remove Bars", "Supprimer les bandes"),
            new Translation("AspectRatio", "Aspect Ratio", "Ratio d'aspect"),
            new Translation("Top", "Top", "Haut"),
            new Translation("Bottom", "Bottom", "Bas"),
            new Translation("Left", "Left", "Gauche"),
            new Translation("Right", "Right", "Droite"),
            new Translation("ReduceNoise", "Reduce Noise", "Réduire le bruit"),
            new Translation("Subtitles", "Subtitles", "Sous-titres"),
            new Translation("ForcedOnly", "Forced Only", "Forcés uniquement"),
            new Translation("Track", "Track", "Piste"),
            new Translation("Mixdown", "Mixdown", "Mixage"),
            new Translation("Start", "Start", "Début"),
            new Translation("End", "End", "Fin"),
            new Translation("Tag", "Tag", "Étiquette"),
            new Translation("Value", "Value", "Valeur"),
            new Translation("AddTag", "Add Tag", "Ajouter une étiquette"),
            new Translation("Destination", "Destination", "Destination"),
            new Translation("SourceHint", "File, folder or pattern...", "Fichier, dossier ou motif..."),

            // Navigation and status
            new Translation("Preferences", "Preferences", "Préférences"),
            new Translation("Options", "Options", "Options"),
            new Translation("Ready", "Ready", "Prêt"),

            // Main page
            new Translation("SameAsSource", "Same as source", "Identique à la source"),
            new Translation("None", "None", "Aucun"),
            new Translation("ScanningSource", "Scanning source...", "Analyse de la source..."),
            new Translation("InvalidSource", "Invalid Source", "Source invalide"),
            new Translation("InvalidSourceMessage",
                            "The selected file could not be opened.",
                            "Le fichier sélectionné n'a pas pu être ouvert."),
            new Translation("UnsupportedAudio", "Unsupported Audio", "Audio non pris en charge"),
            new Translation("UnsupportedAudioMessage",
                            "Whoa... Some of your audio selections are not supported by {0} and will be removed.{1}{1}Are you sure you want to change file formats?",
                            "Attention… Certaines de vos sélections audio ne sont pas prises en charge par {0} et seront supprimées.{1}{1}Voulez-vous vraiment changer de format de fichier ?"),
            new Translation("Transcoding", "Transcoding...", "Transcodage..."),
            new Translation("JobError", "Job Error", "Erreur de tâche"),
            new Translation("JobStartErrorMessage",
                            @"Oops! Your job couldn't be started for some reason. ¯\_(ツ)_/¯",
                            @"Oups ! Votre tâche n'a pas pu démarrer pour une raison quelconque. ¯\_(ツ)_/¯"),
            new Translation("JobStopErrorMessage",
                            @"Oops! Your job couldn't be stopped for some reason. ¯\_(ツ)_/¯",
                            @"Oups ! Votre tâche n'a pas pu être arrêtée pour une raison quelconque. ¯\_(ツ)_/¯"),
            new Translation("StopTranscode", "Stop Transcode", "Arrêter le transcodage"),
            new Translation("StopTranscodeMessage",
                            "Whoa... Are you sure you want to stop and lose your progress?",
                            "Attention… Voulez-vous vraiment arrêter et perdre votre progression ?"),
            new Translation("TranscodeComplete", "Transcode Complete", "Transcodage terminé"),
            new Translation("TranscodeCompleteMessage",
                            "Good news! Your shiny, new video is ready.",
                            "Bonne nouvelle ! Votre nouvelle vidéo est prête."),
            new Translation("TranscodeFailed", "Transcode Failed", "Échec du transcodage"),

            // Source expansion
            new Translation("NoMediaFiles", "No Media Files", "Aucun fichier multimédia"),
            new Translation("NoMediaFilesMessage",
                            "No media files were found in the selected folder or for that pattern.",
                            "Aucun fichier multimédia n'a été trouvé dans le dossier sélectionné ou pour ce motif."),

            // Queue
            new Translation("Queue", "Queue", "File d'attente"),
            new Translation("AddToQueue", "Add to Queue", "Ajouter à la file d'attente"),
            new Translation("AddAllToQueue", "Add All to Queue", "Tout ajouter à la file d'attente"),
            new Translation("StartQueue", "Start Queue", "Démarrer la file d'attente"),
            new Translation("ClearQueue", "Clear Queue", "Vider la file d'attente"),
            new Translation("QueueStatusPending", "Pending", "En attente"),
            new Translation("QueueStatusRunning", "Running", "En cours"),
            new Translation("QueueStatusCompleted", "Completed", "Terminé"),
            new Translation("QueueStatusFailed", "Failed", "Échec"),
            new Translation("QueueStatusCancelled", "Cancelled", "Annulé"),

            // Encoding
            new Translation("HardwareAcceleration", "Hardware Acceleration", "Accélération matérielle"),
            new Translation("Nvenc", "NVENC", "NVENC"),
            new Translation("QuickSync", "Quick Sync", "Quick Sync"),
            new Translation("VideoToolbox", "VideoToolbox", "VideoToolbox"),
            new Translation("Unavailable", "(Unavailable)", "(Indisponible)"),
            new Translation("ResolvedEncoder", "Encoder: {0}", "Encodeur : {0}"),
            new Translation("ResolvedEncoderFallback", "Software: {0}", "Logiciel : {0}"),
            new Translation("Preset", "Preset", "Préréglage"),
            new Translation("Tonemap", "Tone Map", "Mappage tonal"),
            new Translation("WideGamut", "Wide Gamut", "Gamme étendue"),
            new Translation("Hlg", "HLG", "HLG"),
            new Translation("WideGamutWarning",
                            "This source uses a wide colour gamut without HDR metadata. Tone mapping is recommended.",
                            "Cette source utilise une gamme de couleurs étendue sans métadonnées HDR. Le mappage tonal est recommandé."),

            // Disc titles
            new Translation("DiscTitles", "Disc Titles", "Titres du disque"),
            new Translation("ReadingDisc", "Reading disc...", "Lecture du disque..."),
            new Translation("DiscTitleDuration", "Duration: {0}", "Durée : {0}"),
            new Translation("DiscTitlePartLabel", "title{0} {1}/{2}", "titre{0} {1}/{2}"),
            new Translation("DiscChapter", "{0}. {1} ({2})", "{0}. {1} ({2})"),
            new Translation("DiscError", "Disc Error", "Erreur de disque"),
            new Translation("DiscErrorMessage",
                            "The disc could not be read: {0}",
                            "Le disque n'a pas pu être lu : {0}"),
            new Translation("DiscNoTitlesMessage",
                            "No playable titles were found on this disc.",
                            "Aucun titre lisible n'a été trouvé sur ce disque."),
            new Translation("DiscTitleEmpty", "Empty Title", "Titre vide"),
            new Translation("DiscTitleEmptyMessage",
                            "Title {0} has no stream files to queue.",
                            "Le titre {0} n'a aucun fichier à mettre en file d'attente."),
            new Translation("AddTitleToQueue", "Add Title to Queue", "Ajouter le titre à la file d'attente"),

            // Preview
            new Translation("Preview", "Preview", "Aperçu"),
            new Translation("GeneratingPreview", "Generating preview...", "Génération de l'aperçu..."),
            new Translation("PreviewError", "Preview Error", "Erreur d'aperçu"),
            new Translation("PreviewErrorMessage",
                            @"Oops! Your preview didn't show up for some reason. ¯\_(ツ)_/¯",
                            @"Oups ! Votre aperçu ne s'est pas affiché pour une raison quelconque. ¯\_(ツ)_/¯"),

            // Time range validation
            new Translation("TimeFormatHint",
                            "Use HH:MM:SS or MM:SS for start and end times.",
                            "Utilisez HH:MM:SS ou MM:SS pour les heures de début et de fin."),
            new Translation("StartTimeInvalid", "Start time is invalid. {0}", "L'heure de début est invalide. {0}"),
            new Translation("EndTimeInvalid", "End time is invalid. {0}", "L'heure de fin est invalide. {0}"),
            new Translation("StartTimeExceedsDuration",
                            "Start time must be less than the source duration ({0}).",
                            "L'heure de début doit être inférieure à la durée de la source ({0})."),
            new Translation("EndTimeExceedsDuration",
                            "End time must not exceed the source duration ({0}).",
                            "L'heure de fin ne doit pas dépasser la durée de la source ({0})."),
            new Translation("EndTimeGreaterThanZero",
                            "End time must be greater than zero.",
                            "L'heure de fin doit être supérieure à zéro."),
            new Translation("EndTimeAfterStartTime",
                            "End time must be greater than the start time.",
                            "L'heure de fin doit être postérieure à l'heure de début."),

            // General settings
            new Translation("ShowAlertOnCompletion", "Show alert on completion", "Afficher une alerte à la fin"),
            new Translation("DeleteIncompleteFiles", "Delete incomplete files", "Supprimer les fichiers incomplets"),
            new Translation("PreferForcedSubtitles", "Prefer forced subtitles", "Préférer les sous-titres forcés"),
            new Translation("UseSoftSubtitles",
                            "Use soft subtitles when supported",
                            "Utiliser des sous-titres non incrustés si pris en charge"),
            new Translation("Mp4FileExtension", "MP4 file extension", "Extension de fichier MP4"),
            new Translation("MkvFileExtension", "MKV file extension", "Extension de fichier MKV"),
            new Translation("DestinationDirectory", "Destination Directory", "Répertoire de destination"),
            new Translation("Templates", "Templates", "Modèles"),
            new Translation("Language", "Language", "Langue"),
            new Translation("English", "English", "English"),
            new Translation("French", "French", "Français"),
            new Translation("RestartRequired", "(Restart Required)", "(Redémarrage requis)"),

            // Video settings
            new Translation("Deinterlace", "Deinterlace", "Désentrelacer"),
            new Translation("SizeDivisibleBy",
                            "Require that all sizes be divisble by",
                            "Exiger que toutes les tailles soient divisibles par"),
            new Translation("Steps", "Steps", "Étapes"),
            new Translation("SizePresets", "Size Presets", "Préréglages de taille"),
            new Translation("AspectRatioPresets", "Aspect Ratio Presets", "Préréglages de ratio d'aspect"),
            new Translation("Name", "Name", "Nom"),
            new Translation("Width", "Width", "Largeur"),
            new Translation("Height", "Height", "Hauteur"),

            // Audio settings
            new Translation("PassthruMatchingTracks",
                            "Passthru matching tracks",
                            "Transmettre les pistes correspondantes"),
            new Translation("QualityPresets", "Quality Presets", "Préréglages de qualité"),

            // Advanced settings
            new Translation("X264Preset", "x264 Preset", "Préréglage x264"),
            new Translation("X265Preset", "x265 Preset", "Préréglage x265"),
            new Translation("HevcTag", "HEVC Tag", "Étiquette HEVC"),
            new Translation("AacCodec", "AAC Codec", "Codec AAC"),
            new Translation("DolbyDigitalCodec", "Dolby Digital Codec", "Codec Dolby Digital"),
            new Translation("CropDetectOptions", "Crop Detect Options", "Options de détection de recadrage"),
            new Translation("DeinterlaceOptions", "Deinterlace Options", "Options de désentrelacement"),
            new Translation("DenoiseOptions", "Denoise Options", "Options de débruitage"),
            new Translation("TonemapOptions", "Tonemap Options", "Options de mappage tonal"),
            new Translation("TraceLogging", "Trace Logging", "Journalisation des traces"),

            // Sections and enum options
            new Translation("General", "General", "Général"),
            new Translation("Advanced", "Advanced", "Avancé"),
            new Translation("Auto", "Auto", "Auto"),
            new Translation("Manual", "Manual", "Manuel"),
            new Translation("Off", "Off", "Désactivé"),
            new Translation("On", "On", "Activé"),

            // Menus
            new Translation("MenuFile", "_File", "_Fichier"),
            new Translation("MenuOpen", "_Open…", "_Ouvrir…"),
            new Translation("MenuExit", "E_xit", "Q_uitter"),
            new Translation("MenuView", "_View", "_Affichage"),
            new Translation("MenuPreview", "_Preview…", "_Aperçu…"),
            new Translation("MenuTools", "_Tools", "_Outils"),
            new Translation("MenuOptions", "_Options…", "_Options…"),
            new Translation("MenuTemplates", "Temp_lates", "Modè_les"),
            new Translation("MenuSaveAs", "_Save As…", "_Enregistrer sous…"),
            new Translation("MenuManage", "_Manage…", "_Gérer…"),
            new Translation("MenuHelp", "_Help", "_Aide"),
            new Translation("MenuAbout", "_About Tricycle", "_À propos de Tricycle"),

            // Dialogs
            new Translation("SaveTemplate", "Save Template", "Enregistrer le modèle"),
            new Translation("EnterTemplateName",
                            "Please enter a name for the template:",
                            "Veuillez saisir un nom pour le modèle :"),
            new Translation("OverwriteTemplate", "Overwrite Template", "Remplacer le modèle"),
            new Translation("OverwriteTemplateMessage",
                            "A template with that name exists. Would you like to overwrite it?",
                            "Un modèle portant ce nom existe déjà. Voulez-vous le remplacer ?"),
            new Translation("NewTemplate", "New Template", "Nouveau modèle"),
            new Translation("Ok", "OK", "OK"),
            new Translation("Cancel", "Cancel", "Annuler"),

            // About
            new Translation("AboutTitle", "About Tricycle", "À propos de Tricycle"),
            new Translation("Version", "Version {0}", "Version {0}"),
            new Translation("Copyright", "Copyright © 2021 Tricycle Team", "Copyright © 2021 Tricycle Team"),
            new Translation("License", "GPLv2 License", "Licence GPLv2"),
            new Translation("FfmpegNotice",
                            "This software uses executables from the FFmpeg project under the LGPLv2.1.",
                            "Ce logiciel utilise des exécutables du projet FFmpeg sous LGPLv2.1.")
        };

        static readonly Dictionary<string, Translation> _translationsByKey =
            _translations.ToDictionary(t => t.Key, t => t, StringComparer.Ordinal);

        static Language _language = Language.English;

        /// <summary>
        /// Gets the language currently used by the UI.
        /// </summary>
        public static Language CurrentLanguage => _language;

        /// <summary>
        /// Gets every translation in the table.
        /// </summary>
        public static IReadOnlyList<Translation> Entries => _translations;

        /// <summary>
        /// Changes the language used by the UI.
        /// </summary>
        public static void SetLanguage(Language language)
        {
            _language = language;
        }

        /// <summary>
        /// Chooses the language from the configured value and the OS UI culture.
        /// </summary>
        public static void Initialize(string configuredLanguage, CultureInfo uiCulture)
        {
            SetLanguage(LanguageInfo.Resolve(configuredLanguage, uiCulture));
        }

        /// <summary>
        /// Determines whether a key exists in the translation table.
        /// </summary>
        public static bool HasKey(string key)
        {
            return (key != null) && _translationsByKey.ContainsKey(key);
        }

        /// <summary>
        /// Gets the translation of a key in the current language. Unknown keys
        /// are returned unchanged, and a missing French value falls back to English.
        /// </summary>
        public static string Get(string key)
        {
            return Get(_language, key);
        }

        /// <summary>
        /// Gets the translation of a key in a specific language.
        /// </summary>
        public static string Get(Language language, string key)
        {
            if (key == null)
            {
                return null;
            }

            if (_translationsByKey.TryGetValue(key, out var translation))
            {
                return translation.Get(language);
            }

            return key;
        }

        /// <summary>
        /// Gets a formatted translation in the current language.
        /// </summary>
        public static string Format(string key, params object[] args)
        {
            return string.Format(Get(key), args);
        }
    }
}
