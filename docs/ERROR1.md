# ERROR1: תיקיית הפרויקט ב-C נעולה, וה-Remote Control קשור אליה

מצב: **פתוח, מושהה בצד** (2026-12-09). לחזור לזה כשנרצה.

## הבעיה
- דיסק C כמעט מלא, ורצית שהפרויקט יישב על D.
- הסשנים של Claude קשורים לסביבה שנוצרה מהתיקייה ב-C (`C:\Users\User\Documents\TiktokStreakSaver`, סביבה `env_014gKd...`). הרצה מ-D יוצרת סביבה חדשה (`env_01Uhk...`) בלי הסשנים.
- העברה (`Move-Item`) ומחיקה (`Remove-Item`) של התיקייה ב-C נכשלו: "in use" / "Access denied". חלק מהזמן הנעילה נגרמה מחלון PowerShell ממוזער שהקיצור ב-Startup מפעיל, וחלק מהזמן מחלון שהיה בתוך התיקייה.
- ב-C הופיעה אזהרה: "this directory is not a git repository" (ה-`.git` שם לא נקרא כראוי).

## מה נעשה
- נוצר `D:\TiktokStreakSaver` עם כל הקבצים, `.git` ו-`.claude`. נבדק: `git status` תקין, ענף `claude/apk-smoke-test` מסונכרן מול origin.
- קיצור ב-Startup (`ClaudeRemoteControl.lnk`) מצביע **על C** ומפעיל `claude remote-control` בכניסה לחשבון.
- הוגדר `powercfg /change standby-timeout-ac 0` (נאמר לך להריץ, לא אומת).
- בוצעה הפעלה מחדש של המחשב לשחרור נעילות.
- C **לא נמחק** ולא שונה שמו. הגיבוי ב-D קיים.

## התוכנית הבטוחה להמשך (לא בוצעה)
מטרה: הקבצים ב-D, אבל הנתיב C נשאר, כך שהסשנים נשמרים.
1. לעצור את ה-Remote Control:
   `Get-CimInstance Win32_Process | Where-Object { $_.CommandLine -match 'remote-control' } | ForEach-Object { Stop-Process -Id $_.ProcessId -Force }`
2. לעבור לתיקייה אחרת (`cd $HOME`) ולשנות שם: `Rename-Item "$HOME\Documents\TiktokStreakSaver" "TiktokStreakSaver.old"`
3. ליצור קישור: `cmd /c mklink /J "$HOME\Documents\TiktokStreakSaver" D:\TiktokStreakSaver`
4. להפעיל `claude remote-control` מנתיב C ולוודא ששני הסשנים מופיעים.
5. רק אחרי שהכול עובד: למחוק את `TiktokStreakSaver.old`.

## אזהרות
- לא להריץ `Remove-Item -Recurse` על הקישור אחרי שנוצר: זה עלול למחוק את הקבצים ב-D.
- לא למחוק את C לפני שהקישור נבדק.
- אם `Rename-Item` נכשל, משהו עדיין נועל את התיקייה (תהליך `claude.exe` או PowerShell בתוכה).

## נושאים נפרדים (לא ERROR1)
- האפליקציה קורסת בהפעלה על הטלפון. אין עדיין `logcat`.
- Deploy Web Showcase נכשל כי GitHub Pages לא מופעל.
- אין keystore קבוע.
