# הורדת Streak Saver (עדכני ל-2026-12-09)

> **חשוב: אין עדיין APK חדש שנבדק.**
> הבנייה האחרונה של הענף הנוכחי בוטלה באמצע לבקשתך (לבנות על המחשב ולא בענן). ה-APK היחיד שקיים הוא ישן, ולא ברור אם הוא עדיין קורס בהפעלה.

## מה קיים עכשיו

| פריט | סטטוס |
|---|---|
| APK מוכן להורדה | `debug-build-5`, ישן ולא נבדק על טלפון. ייתכן שהוא קורס בהפעלה |
| קישור | https://github.com/LEONTHEBSS/TiktokStreakSaver/releases/tag/debug-build-5 |
| קוד מעודכן | ענף `claude/apk-smoke-test` (manifest מוקשח, כתובת עדכון תוקנה, workflow חדש) |
| APK מהקוד המעודכן | **לא נבנה עדיין** |

## איך לבנות APK על המחשב שלך (Windows, בלי ענן)

**דרישות:** .NET 9 SDK, JDK 17, ורכיב MAUI לאנדרואיד.

```powershell
winget install --id Microsoft.DotNet.SDK.9 -e
```
```powershell
winget install --id Microsoft.OpenJDK.17 -e
```
```powershell
dotnet workload install maui-android
```

סגור ופתח PowerShell מחדש, ואז בתיקיית הפרויקט:

```powershell
dotnet build src\TiktokStreakSaver\TiktokStreakSaver.csproj -f net9.0-android -c Debug -p:TargetFrameworks=net9.0-android -p:SkipIosNativeBuild=true -p:EmbedAssembliesIntoApk=true
```

הקובץ ייווצר כאן (חפש את `*-Signed.apk`):

```
src\TiktokStreakSaver\bin\Debug\net9.0-android\
```

## התקנה בטלפון
1. מחק את הגרסה הישנה אם מותקנת (החתימה שונה).
2. העבר את ה-APK לטלפון, ואפשר התקנה ממקורות לא ידועים.
3. התקן והפעל.
4. אם האפליקציה קורסת: חבר לכבל, הפעל `adb logcat -d > log.txt`, ושלח את `log.txt`.

## בנייה בענן (אם תחליט לאשר)
ה-workflow `.github/workflows/debug-apk.yml` בענף `claude/apk-smoke-test` בונה Release, בודק באמולטור שהאפליקציה לא קורסת, ומעלה את ה-APK כ-artifact. הוא לא הורץ עד הסוף. הרצה מצריכה את אישורך המפורש.

## עדכונים באפליקציה
- כתובת העדכון מצביעה על `LEONTHEBSS/TiktokStreakSaver`.
- כדי שעדכון יותקן מעל הגרסה הקודמת צריך keystore קבוע ו-secrets (`ANDROID_KEYSTORE_BASE64`, `ANDROID_SIGNING_PASSWORD`). בלעדיהם כל גרסה נחתמת במפתח אחר.
