using UnityEngine;

namespace AimTrainer.Data
{
    /// <summary>
    /// Подключённые внешние ассеты (раздел 16 ТЗ).
    ///
    /// Ссылается на материалы, спрайты и звуки, которые редакторный инструмент
    /// находит в папке Assets/ThirdParty. Если ассета нет, используется
    /// сгенерированная замена, поэтому игра всегда остаётся работоспособной.
    /// </summary>
    [CreateAssetMenu(menuName = "Aim Trainer/Game Assets", fileName = "GameAssets")]
    public sealed class GameAssets : ScriptableObject
    {
        public const string ResourcePath = "Config/GameAssets";

        [Header("Окружение")]
        public Material floorMaterial;
        public Material wallMaterial;
        public Material coverMaterial;
        public Material accentMaterial;

        [Header("Спрайты")]
        public Sprite targetSprite;

        [Tooltip("Спрайты частиц для вспышек попадания.")]
        public Texture2D[] particleTextures;

        [Tooltip("Спрайты прицела. Пусто — используется нарисованный кодом.")]
        public Sprite[] crosshairSprites;

        [Header("Звук")]
        public AudioClip[] shotSounds;
        public AudioClip[] impactSounds;
        public AudioClip[] uiSounds;
        public AudioClip[] completeSounds;

        [Header("Музыка")]
        public AudioClip gameMusic;

        /// <summary>Подключены ли внешние ассеты хотя бы в одной категории.</summary>
        public bool HasExternalAssets =>
            floorMaterial != null || targetSprite != null || particleTextures.Length > 0
            || shotSounds.Length > 0 || impactSounds.Length > 0 || uiSounds.Length > 0;

        private void OnValidate()
        {
            particleTextures ??= new Texture2D[0];
            crosshairSprites ??= new Sprite[0];
            shotSounds ??= new AudioClip[0];
            impactSounds ??= new AudioClip[0];
            uiSounds ??= new AudioClip[0];
            completeSounds ??= new AudioClip[0];
        }
    }

    /// <summary>
    /// Глобальный доступ к подключённым ассетам.
    /// Загружает объект один раз и всегда возвращает значение:
    /// если ассета нет, вызывающий код берёт сгенерированную замену.
    /// </summary>
    public static class GameAssetsAccess
    {
        private static GameAssets _cached;

        public static GameAssets Current
        {
            get
            {
                if (_cached == null)
                    _cached = Resources.Load<GameAssets>(GameAssets.ResourcePath);

                return _cached;
            }
        }

        /// <summary>Сбрасывает кэш: нужно после пересборки подключения ассетов.</summary>
        public static void Invalidate() => _cached = null;

        /// <summary>Выбирает случайный ассет из набора: даёт разнообразие звучаний.</summary>
        public static T Pick<T>(T[] items) where T : Object
        {
            if (items == null || items.Length == 0)
                return null;

            int index = Random.Range(0, items.Length);
            return items[index] != null ? items[index] : null;
        }

        /// <summary>Спрайт мишени из набора либо сгенерированный.</summary>
        public static Sprite TargetSpriteOrFallback(Sprite generated)
        {
            return Current != null && Current.targetSprite != null ? Current.targetSprite : generated;
        }

        /// <summary>Текстура частицы из набора либо сгенерированная.</summary>
        public static Texture2D ParticleOrFallback(Texture2D generated)
        {
            Texture2D picked = Current != null ? Pick(Current.particleTextures) : null;
            return picked != null ? picked : generated;
        }
    }
}