# Assignment 13 — Juice Pass

## Карта скриптов

```
PlayerController, PlayerShooting, PlayerHealth, BossHealth, Coin, LevelLoader
        │
        ├─ JuiceManager.Burst(Fx.X, точка) ─▶ префаб из Resources/Fx (сам удаляется: Stop Action = Destroy)
        ├─ JuiceManager.Shake(время, сила) ─▶ CameraShake на камере
        ├─ JuiceManager.Freeze(секунды) ────▶ HitStop (Time.timeScale = 0 на 0.05–0.1 с)
        ├─ CharacterFx.Flash() / Dissolve() ▶ Shader Graph CharacterFx (_FlashAmount, _Dissolve)
        └─ PlayerAnimation.Squash() ────────▶ сжатие и вытягивание картинки, коллайдер не меняется
AdventureUI (VISUAL FX, SHOW FPS) ─▶ SaveManager.SetVisuals ─▶ save.json и JuiceManager.Refresh ─▶ Volume вкл/выкл
AdventureUI.ShowPause, LevelLoader.Result ─▶ HitStop.Cancel
```

Геймплей не знает про частицы, камеру и время. Он сообщает, что произошло, а JuiceManager проверяет переключатель `On` и запускает эффект.

## События

| Событие | Частицы | Вспышка | Тряска | Hit stop |
|---|---|---|---|---|
| Попадание по боссу | 18 золотых искр из точки удара | да | 0.15 с, 0.08 | 0.05 с |
| Смерть босса | ещё 40 искр | растворение 0.7 с | 0.4 с, 0.25 | 0.1 с |
| Урон игроку | 14 красных | да | 0.2 с, 0.12 | 0.05 с |
| Смерть игрока | 24 красных и золотых | растворение 0.7 с | 0.3 с, 0.18 | 0.08 с |
| Монета, аптечка | 12 золотых, 14 зелёных | — | — | — |
| Прыжок, приземление | 6 и 12 частиц пыли | сжатие спрайта | — | — |
| Выстрел | 6 искр | — | — | — |
| Победа | 45 конфетти | — | — | — |

Большие события получают большие эффекты, монета камеру не трясёт.

## Shader Graph `CharacterFx`

- **Вспышка:** `Lerp(спрайт, _FlashColor, _FlashAmount)`. 0 — обычный спрайт, 1 — белый.
- **Растворение:** `Position (World) × 16 → Floor → Simple Noise` даёт шум крупными пикселями под пиксель-арт. `Step(_Dissolve, шум)` решает, какие пиксели остаются, и умножается на альфу спрайта.
- **Горящий край:** разность двух Step, с `_Dissolve` и `_Dissolve + _EdgeWidth`, даёт тонкую полосу. Она умножается на HDR-цвет и светится через Bloom.
- Граф работает на игроке и боссе. Материал общий, значения меняет `MaterialPropertyBlock`.

## Постобработка

Глобальный Volume создаёт JuiceManager, профиль `Assets/Resources/Fx/ForestPostFX`. Post Processing включён на камерах всех уровней.

- **Bloom:** порог 1.05, сила 0.8, High Quality Filtering выключен, Downscale Quarter. Порог выше единицы, поэтому светятся только HDR-эффекты, а не облака.
- **Color Adjustments:** контраст +10, насыщенность +5, лёгкий тёплый фильтр.
- **Vignette:** 0.24.

## Что проверить и снять на телефоне

Эти пункты нельзя сделать в редакторе. Кадры в `Docs/Assignment13Proof` сняты в редакторе и не заменяют снимки с телефона.

1. **Вместо APK:** задание разрешает пользователям iPhone короткое видео, записанное с телефона (Пункт управления → Запись экрана).
2. **Скриншот FPS:** Settings → SHOW FPS: ON, зайти в уровень с боссом, сделать скриншот во время боя. Должно быть 30 или больше. В Unity Remote игра работает на компьютере, и счётчик показывает FPS компьютера. Для честного числа нужна игра, установленная на телефон.
3. **Profiler, подключённый к телефону:** нужна установленная Development-сборка. Для iPhone её собирают через Xcode на Mac (Development Build и Autoconnect Profiler). Для Android есть меню **Forest Adventure → Build Assignment 13 APK (Profiler)**, но путь к проекту должен быть без кириллицы, иначе Unity не соберёт APK.
4. **Читаемость:** держать телефон на вытянутой руке. Врагов, предупреждения атак, джойстик и кнопки должно быть видно всегда.

## Видео на английском, 2–3 минуты

**0:00 — intro.** “This is Forest Adventure. For Assignment Thirteen I added a juice pass: particles, a hit flash and dissolve shader, screen shake, hit stop and post-processing.”

**0:10 — before and after.** SHOW FPS включён. Ударить босса с FX OFF, нажать на счётчик и повторить тот же удар с FX ON. В монтаже поставить оба фрагмента рядом. “The same boss, the same shot. Effects off: the hit feels flat. Effects on: sparks fly from the contact point, the boss flashes white, the camera shakes a little and the game freezes for 0.05 seconds.”

**0:45 — events.** Прыжок и приземление, монета, аптечка, урон, смерть босса, победа. “Landing makes dust and squashes the sprite. Coins give gold sparks, healing gives green ones. Strong hits shake the screen, a coin does not. The win has confetti.”

**1:20 — shader.** Открыть `CharacterFx` в Shader Graph. “One Shader Graph does two things. A Lerp node mixes the sprite with white by Flash Amount. For the dissolve, a Step node compares pixel noise with the Dissolve value, and a thin HDR edge glows as the character burns away. I change the values with a MaterialPropertyBlock, so no new material is created on a hit.”

**1:50 — post-processing and performance.** Показать счётчик FPS на телефоне и назвать число с экрана. “Bloom, color adjustments and a vignette run in one global Volume. The bloom threshold is above one, so only the effects glow. On my phone the game runs at [the number on the screen] FPS with all effects on.”

**2:10 — script map.** Показать схему выше. “Gameplay scripts only tell JuiceManager what happened. It checks the on/off switch and calls the particles, CameraShake and HitStop. Hit stop waits in real time, and pausing cancels it first, so time always returns to normal.”

## Вопросы на защите

- **Почему `WaitForSecondsRealtime`?** При `timeScale = 0` обычный `WaitForSeconds` никогда не закончится.
- **Что будет, если нажать паузу во время заморозки?** `HitStop.Cancel()` завершает её до паузы, поэтому игра не включится сама.
- **Куда деваются частицы?** Looping выключен, Stop Action = Destroy: объект удаляет себя сам.
- **Почему не `new Material` на удар?** Каждый удар оставлял бы в памяти новый материал.
- **Почему облака не светятся?** Их яркость не выше 1, а порог Bloom 1.05.
