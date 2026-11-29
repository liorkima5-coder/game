# Squad Rush: התקנה ובדיקה של Phase 1

## ⚡ דרך מהירה (מומלצת)
1. מעתיקים את התיקייה `Assets/_Project` מהריפו לתוך `Assets` של פרויקט Unity 6 שנוצר מתבנית **Universal 3D**.
2. מחכים שהקומפילציה תסתיים. ב-Console לא אמורות להיות שגיאות אדומות.
3. בתפריט העליון: **Tools → Squad Rush → Build Test Scene**. הסקריפט יוצר Layers, חומרים, Prefabs וסצנה מוכנה.
4. בלשונית Game בוחרים רזולוציה **1080×1920**, ואז **▶ Play**, קליק בתוך חלון Game וגרירה.

השלבים הידניים שבהמשך הם רק למי שרוצה להבין מה הסקריפט עושה.

---

מטרה: ללחוץ Play, לגרור את הצבא ימינה ושמאלה, ולראות ירי אוטומטי שפוגע במטרות. הכול בצורות בסיסיות (Greybox).

## 0. פרויקט
1. Unity 6 LTS (6000.x). תבנית **Universal 3D (URP)**.
2. `File → Build Profiles` ← Android (או iOS) ← Switch Platform.
3. `Project Settings → Player → Resolution and Presentation` ← Default Orientation = **Portrait**.
4. בחלון Game: רזולוציה **1080×1920**, או שימוש ב-Device Simulator.
5. Input: הקוד עובד גם עם Input System החדש וגם עם הישן. אם מופיעה שגיאה על `UnityEngine.InputSystem`, צריך להתקין את החבילה **Input System** או לשנות את `Active Input Handling` ל-**Both**.
6. בשלב הזה לא מוסיפים קובצי `.asmdef`.

## 1. העתקת הקבצים
מעתיקים את התיקייה `Assets/_Project` מהריפו לתוך `Assets` של הפרויקט.

## 2. שכבות (Layers)
`Project Settings → Tags and Layers`:

| מספר | שם |
|---|---|
| 6 | Player |
| 7 | Enemy |
| 8 | Gate |
| 9 | Barrel |

`Project Settings → Physics → Layer Collision Matrix`: מבטלים את הסימון **Player × Player**.

## 3. חומרים (Materials), בתיקייה `_Project/Materials`
- `M_Soldier`: URP/Lit, כחול
- `M_Bullet`: URP/Unlit, צהוב
- `M_Track`: URP/Lit, אפור כהה
- `M_Target`: URP/Lit, אדום

(SRP Batcher פעיל כברירת מחדל ב-URP, ולכן לא צריך לגעת ב-GPU Instancing.)

## 4. Prefabs, בתיקייה `_Project/Prefabs`

### P_Soldier
1. יוצרים Empty בשם `P_Soldier` ומגדירים לו Layer = **Player**.
2. על השורש מוסיפים **SoldierUnit**, ו-**Capsule Collider** עם `Is Trigger` ✔, Center (0, 0.4, 0), Radius 0.2, Height 0.8.
3. ילד ראשון: `3D Object → Capsule` עם Position (0, 0.4, 0) ו-Scale (0.4, 0.4, 0.4). **מוחקים לו את ה-Collider** ומחילים את `M_Soldier`.
4. ילד שני: Empty בשם `Muzzle` במיקום (0, 0.45, 0.3). גוררים אותו לשדה `Muzzle` ב-SoldierUnit.

### P_Bullet
1. `3D Object → Sphere` בשם `P_Bullet`, Scale (0.18, 0.18, 0.18). **מוחקים את ה-Sphere Collider** ומחילים את `M_Bullet`.
2. ב-Mesh Renderer מגדירים Cast Shadows = **Off**.
3. מוסיפים את הרכיב **Bullet**. אפשר גם להוסיף TrailRenderer קצר (Time 0.08) ולגרור אותו לשדה `Trail`, אבל זה לא חובה.

### P_TargetDummy (לבדיקה בלבד)
1. `3D Object → Cube` בשם `P_TargetDummy`, Layer = **Enemy**, Scale (1.5, 1.5, 1.5), Position Y = 0.75. משאירים את ה-Box Collider (לא Trigger) ומחילים את `M_Target`.
2. מוסיפים את הרכיב **TargetDummy**.
3. אפשר להוסיף ילד `3D Object → Legacy → 3D Text` עם Position (0, 0.8, 0), Character Size 0.1 ו-Anchor Middle Center, ולגרור אותו לשדה `Health Label`.

## 5. הסצנה (`_Project/Scenes/Game.unity`)
1. **Track**: מישור (Plane) עם Position (0, 0, 145) ו-Scale (0.8, 1, 30). זה נותן רוחב 8 ואורך 300. מחילים את `M_Track`.
2. **_Managers**: Empty עם הרכיבים **GameManager** ו-**ObjectPooler**.
   - Pools: `P_Soldier` עם Prewarm של **60**, ו-`P_Bullet` עם Prewarm של **300**.
3. **Squad**: Empty במיקום (0, 0, 0), Layer = Player.
   - מוסיפים **Rigidbody** עם `Is Kinematic` ✔ ו-`Use Gravity` ✘. זה נחוץ ל-Triggers של השערים ב-Phase 2.
   - מוסיפים **SquadController**.
   - יוצרים ילד Empty בשם `Formation` וגוררים אותו לשדה `Formation Root`.
   - Soldier Prefab = `P_Soldier`, Bullet Prefab = `P_Bullet`.
   - **Hit Mask** = Enemy + Gate + Barrel.
4. **Main Camera**: מוסיפים **CameraFollow** עם Target = Squad, Offset (0, 13, -9), Pitch 52, ו-Field of View 55 ב-Camera.
5. **Directional Light**: Rotation (50, -30, 0).
6. מפזרים 4–5 מופעים של `P_TargetDummy` לאורך המסלול, ב-X בין ‎-3 ל-3 וב-Z בין 20 ל-120.

## 6. בדיקה
- **Play**, ואז לחיצה או קליק מתחילים את הריצה. גרירה מזיזה את הצבא ימינה ושמאלה.
- החיילים יורים אוטומטית, והמטרות מאבדות HP ומופיעות מחדש אחרי שהן מושמדות.
- בזמן Play, בתפריט ⋮ של SquadController ב-Inspector יש `Debug/+10 Soldiers` ו-`Set 35 Soldiers` לבדיקת המערך.
- ב-Z=250 מגיעים ל-Victory (שדה `Debug Finish Z`). לחיצה נוספת מחזירה ל-Home ומאפסת.

## 7. בדיקת ביצועים
- `Window → Analysis → Profiler` ← CPU ← Hierarchy, וממיינים לפי **GC Alloc**. בזמן ריצה צריך להיות **0 B**. המטרות ב-TargetDummy הן חריג מכוון, כי זה כלי בדיקה בלבד.
- ב-Console לא אמורה להופיע אזהרה `Pool ... exhausted`. אם היא מופיעה, מגדילים את ה-Prewarm.
