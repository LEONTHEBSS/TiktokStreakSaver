using System.ComponentModel;
using System.Text.RegularExpressions;

namespace TiktokStreakSaver.Services;

/// <summary>
/// Hebrew layer: translates on-screen labels, buttons and placeholders as they appear and sets
/// right-to-left. Text the user types is never touched. Unknown strings stay in English.
/// </summary>
public static class Loc
{
    private const string Key = "ui_language";
    private static bool _hooked;

    public static bool Hebrew
    {
        get => Preferences.Default.Get(Key, System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "he" ? "he" : "en") == "he";
        set => Preferences.Default.Set(Key, value ? "he" : "en");
    }

    public static string T(string text)
    {
        if (!Hebrew || string.IsNullOrEmpty(text)) return text;
        if (Words.TryGetValue(text, out var hit)) return hit;
        foreach (var (pattern, replacement) in Patterns)
            if (pattern.IsMatch(text)) return pattern.Replace(text, replacement);
        return text;
    }

    public static void Hook(Application app)
    {
        if (_hooked) return;
        _hooked = true;
        app.DescendantAdded += (_, e) => Attach(e.Element);
    }

    private static void Attach(Element element)
    {
        if (element is not (Label or Button or Entry or Editor or Page)) return;
        element.PropertyChanged -= OnChanged;
        element.PropertyChanged += OnChanged;
        Translate(element);
    }

    private static void OnChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is "Text" or "Placeholder" && sender is Element element)
            Translate(element);
    }

    private static void Translate(Element element)
    {
        // Setting an equal value raises no event, so this cannot loop.
        switch (element)
        {
            case Page page:
                page.FlowDirection = Hebrew ? FlowDirection.RightToLeft : FlowDirection.LeftToRight;
                break;
            case Label label when label.Text != null: label.Text = T(label.Text); break;
            case Button button when button.Text != null: button.Text = T(button.Text); break;
            case InputView input when input.Placeholder != null: input.Placeholder = T(input.Placeholder); break;
        }
    }

    private static readonly (Regex, string)[] Patterns =
    {
        (new Regex("^Hi, (.*)$"), "היי, $1"),
        (new Regex("^Last sent: (.*)$"), "נשלח לאחרונה: $1"),
        (new Regex("^Last (\\d+) runs tracked$"), "$1 הריצות האחרונות"),
        (new Regex("^(\\d+) of (\\d+) unlocked · best streak (\\d+)$"), "$1 מתוך $2 נפתחו · רצף שיא $3"),
        (new Regex("^(\\d+) active days, (\\d+) messages.*$"), "$1 ימים פעילים, $2 הודעות")
    };

    private static readonly Dictionary<string, string> Words = Table(
        "Send now to all selected=שליחה עכשיו לכל הנבחרים|Mixed=מעורב|" +
        "Sends your streak message on your schedule=שולחת את הודעת הרצף בזמן שבחרתם|You choose which friends and groups get it=אתם בוחרים אילו חברים וקבוצות יקבלו אותה|You sign in on TikTok's own page inside the app=הכניסה נעשית בדף של TikTok בתוך האפליקציה|Login Required=נדרשת כניסה|N/A=אין|First spark=ניצוץ ראשון|Warming up=מתחממים|One week=שבוע|One month=חודש|Diamond=יהלום|One year=שנה|Squad=חבורה|Streak royalty=מלכות הרצפים|Unlocked=נפתח|Send your first streak message=שלחו הודעת רצף ראשונה|3 days in a row=3 ימים ברצף|7 days in a row=7 ימים ברצף|30 days in a row=30 ימים ברצף|100 days in a row=100 ימים ברצף|365 days in a row=365 ימים ברצף|5 friends enabled=5 חברים פעילים|100 messages sent=100 הודעות נשלחו|Keep your streaks alive, automatically.=שומרים על הרצפים שלכם, אוטומטית.|About this app=על האפליקציה|Open source=קוד פתוח|Credits=קרדיטים|Specifically credited:=קרדיט מיוחד:|Continue=המשך|Streak Saver is designed to automate and protect your TikTok streaks. It runs natively in the background on a schedule you configure, finding and messaging your friends so you are less likely to miss a day.=Streak Saver שומרת על הרצפים שלכם ב-TikTok. היא רצה ברקע בזמן שקבעתם, מוצאת את החברים ושולחת להם הודעה, כדי שלא תפספסו יום.|Midnight: layered blue-black surfaces with a soft colour glow.=חצות: שכבות בכחול-שחור עם זוהר צבעוני רך.|Glass: frosted translucent panels over a deep indigo backdrop, with luminous edges.=זכוכית: לוחות שקופים וחלביים על רקע אינדיגו עם שוליים זוהרים.|AMOLED: true black with crisp hairlines and neon accent strokes. Easy on OLED batteries.=AMOLED: שחור מלא עם קווים דקים וניאון, חוסך סוללה במסכי OLED.|" +
        "About=אודות|Achievements=הישגים|Activity=פעילות|Add=הוספה|Allow=אישור|Allow Exact Scheduling=אישור תזמון מדויק|Allow Status Notifications=אישור התראות סטטוס|" +
        "Animations, particles and confetti. Off also stops the background.=אנימציות, חלקיקים וקונפטי. כיבוי עוצר גם את הרקע.|" +
        "Anticipate today's run when the system battery-low warning fires=להקדים את הריצה של היום כשהסוללה חלשה|App icon=סמל האפליקציה|Appearance=מראה|Automation=אוטומציה|" +
        "Avatar frame=מסגרת תמונה|Awards=פרסים|Background=רקע|Background Automation=אוטומציה ברקע|Battery restrictions are enabled=הגבלות סוללה פעילות|Cancel=ביטול|" +
        "Chat Priority=עדיפות צ'אטים|Check for updates=בדיקת עדכונים|Checking...=בודק...|Checking…=בודק…|Choose whether friends or groups are processed first=בחירה אם לשלוח קודם לחברים או לקבוצות|" +
        "Clear=ניקוי|Colour=צבע|Continue to remaining users when one is not found=להמשיך לשאר כשמשתמש לא נמצא|Corners=פינות|Daily Automation Progress=התקדמות יומית|" +
        "Daily Schedule=תזמון יומי|Daily reminder=תזכורת יומית|Dashboard=ראשי|Data=נתונים|Delete=מחיקה|Disable All=כיבוי הכל|Disable Battery Restrictions=ביטול הגבלות סוללה|" +
        "Display name (optional)=שם תצוגה (לא חובה)|Edit=עריכה|Enable All=הפעלת הכל|Enabled=פעילים|Enter your streak message...=כתבו את הודעת הרצף...|Export=ייצוא|" +
        "Export Friend List=ייצוא רשימת חברים|Export System Logs=ייצוא יומני מערכת|Friends=חברים|Group=קבוצה|Group Chats=צ'אטים קבוצתיים|Group chat name (as it appears in TikTok)=שם הקבוצה כפי שמופיע ב-TikTok|" +
        "Groups=קבוצות|History=היסטוריה|Home=בית|Import=ייבוא|Keep streaks alive automatically=שומרים על הרצפים אוטומטית|Last 28 days=28 הימים האחרונים|Last Run=ריצה אחרונה|" +
        "List Management=ניהול רשימות|Live Activity=פעילות חיה|Log in=כניסה|Login to TikTok=כניסה ל-TikTok|Logout / Clear Session=התנתקות|Manage direct messages and group chats=ניהול הודעות וקבוצות|" +
        "Message sent to each friend during a streak run=ההודעה שנשלחת לכל חבר|Messages sent, last 7 days=הודעות ב-7 הימים האחרונים|Motion=תנועה|Navigation bar=סרגל ניווט|" +
        "Need an idea? Pick a mood=צריכים רעיון? בחרו מצב רוח|Never=אף פעם|Never sent=טרם נשלח|Next Scheduled Run=הריצה הבאה|Next send=השליחה הבאה|No activity yet.=אין עדיין פעילות.|No data yet=אין עדיין נתונים|" +
        "No friends added. Tap 'Add' to begin.=אין חברים. לחצו על 'הוספה'.|No groups added. Tap 'Add' to begin.=אין קבוצות. לחצו על 'הוספה'.|Not logged in=לא מחוברים|Not scheduled=לא מתוזמן|" +
        "Notify me 1 hour and 10 minutes before sending, and at 23:30 if not sent=להתריע שעה ו-10 דקות לפני השליחה, וב-23:30 אם לא נשלח|Pick from TikTok=בחירה מ-TikTok|Priority=עדיפות|Privacy Policy=מדיניות פרטיות|Profile card=כרטיס פרופיל|" +
        "Pull down to check for updates=משכו למטה לבדיקת עדכונים|Randomize Messages=הודעות אקראיות|Remaining=נותרו|Retry Failed=ניסיון חוזר|Run Configuration=הגדרות ריצה|Run Interval=מרווח ריצה|Run Log=יומן ריצות|" +
        "Run Now=שליחה עכשיו|Run at the same time every day instead of every N hours=לרוץ באותה שעה כל יום|Run history & logs=היסטוריה ויומנים|Save=שמירה|Schedule, look and account=תזמון, מראה וחשבון|" +
        "Search friends...=חיפוש חברים...|Search groups...=חיפוש קבוצות...|Send a unique built-in streak message to each friend=הודעה מוכנה שונה לכל חבר|Send streaks if battery is running low=לשלוח כשהסוללה נחלשת|" +
        "Send time=שעת שליחה|Sent Today=נשלחו היום|Sent today=נשלחו היום|Session OK=מחובר|Session active=מחובר|Set up in Settings=הגדרה במסך ההגדרות|Settings=הגדרות|Skip Unreachable=דילוג על לא זמינים|" +
        "Sticker Studio=סטודיו מדבקות|Stop Processing=עצירה|Streaks=רצפים|Style=סגנון|Success=הצלחה|Tap below to login=לחצו למטה לכניסה|Tap the photo to change it. Name and photo can be changed anytime.=לחצו על התמונה להחלפה.|" +
        "TikTok Account=חשבון TikTok|TikTok Streak Automation=אוטומציית רצפים ל-TikTok|TikTok login required=נדרשת כניסה ל-TikTok|TikTok username (without @)=שם משתמש ב-TikTok (בלי @)|" +
        "To automate streaks reliably in the background, your device requires the following:=כדי שהשליחה ברקע תעבוד, צריך לאשר:|Total=סה\"כ|View Details=פרטים|" +
        "You must log in to TikTok before any streak messages can be sent.=צריך להתחבר ל-TikTok לפני שליחה.|Your display name=שם התצוגה שלכם|days in a row=ימים ברצף|days in app=ימים באפליקציה|app count=ספירת האפליקציה|Current streak=רצף נוכחי|Optional. The app counts on from this number.=לא חובה. האפליקציה תמשיך לספור מהמספר הזה.|sent=נשלחו|" +
        "Keep every streak alive=שומרים על כל רצף|Sign in with TikTok=כניסה עם TikTok|Not now=לא עכשיו|Tap to skip=לחצו לדילוג|Skip=דילוג|Next=הבא|Start=מתחילים|" +
        "Welcome to Streak Saver=ברוכים הבאים ל-Streak Saver|A quick tour of the app. You can skip it at any time.=סיור קצר באפליקציה. אפשר לדלג בכל רגע.|Choose your friends=בחרו חברים|" +
        "Open Friends and add the people and groups that should get your message.=במסך חברים מוסיפים את מי שיקבל את ההודעה.|Set a schedule=קבעו תזמון|" +
        "In Settings, turn on the daily schedule and allow the permissions the app asks for.=בהגדרות מפעילים תזמון יומי ומאשרים את ההרשאות.|Concept=קונספט|Font=גופן|Realistic 3D=תלת־ממד ריאליסטי|Neon Futurist=ניאון עתידני|Liquid Glass=זכוכית נוזלית|Luxury Game=משחק יוקרתי|Luxury Minimal=מינימליזם יוקרתי|Watch your flames=עקבו אחרי הלהבות|" +
        "Each friend has a flame that grows with the count. You can replay this tour from Settings.=לכל חבר להבה שגדלה עם המספר. אפשר לחזור לסיור מההגדרות.|" +
        "Accessibility=נגישות|High contrast=ניגודיות גבוהה|Reduce motion=הפחתת תנועה|Language=שפה|Replay tutorial=הצגת הסיור מחדש|" +
        "Midnight=חצות|Glass=זכוכית|Sharp=חד|Rounded=מעוגל|Soft=רך|Floating=צף|Docked=מעוגן|Minimal=מינימלי|None=ללא|Embers=גחלים|Aurora=זוהר|Starfield=כוכבים|NeonGrid=רשת ניאון|Wireframe=שלד|" +
        "Off=כבוי|Subtle=עדין|Full=מלא|Classic=קלאסי|Banner=באנר|Compact=קומפקטי|Ring=טבעת|Spin=סיבוב|Pulse=פעימה|Orbit=מסלול");

    private static Dictionary<string, string> Table(string packed) =>
        packed.Split('|').Select(p => p.Split('=', 2)).GroupBy(p => p[0]).ToDictionary(g => g.Key, g => g.First()[1]);
}
