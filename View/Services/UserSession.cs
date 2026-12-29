using Model;

namespace View.Services
{
    // שירות ששומר את פרטי המשתמש המחובר באתר.
    public class UserSession
    {
        // אפשר לקרוא את הפרטים מבחוץ,
        // אבל לשנות אותם רק דרך פעולות המחלקה.
        public int UserId { get; private set; }
        public string Username { get; private set; } = string.Empty;
        public string Email { get; private set; } = string.Empty;
        public int RoleId { get; private set; }
        public string RoleName { get; private set; } = string.Empty;

        // V13: כתובת תמונת הפרופיל של המשתמש המחובר.
        // אם אין תמונה, הכתובת נשארת ריקה.
        public string ProfileImageUrl { get; private set; } = string.Empty;

        // משתמש נחשב מחובר אם יש לו מזהה גדול מאפס.
        public bool IsLoggedIn => UserId > 0;

        // אירוע שמודיע לרכיבי האתר שהמשתמש המחובר השתנה.
        public event Action? OnChange;

        // שמירת פרטי המשתמש לאחר התחברות מוצלחת.
        public void Login(User user)
        {
            UserId = user.Id;
            Username = user.Username;
            Email = user.Email;
            RoleId = user.RoleID;
            RoleName = user.Role;

            // V13: מנקים את תמונת המשתמש הקודם
            // עד שתיטען תמונת המשתמש הנוכחי.
            ProfileImageUrl = string.Empty;

            // מודיעים לרכיבים שצריך לעדכן את התצוגה.
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }


        // V13: פעולה שמעדכנת את תמונת הפרופיל של המשתמש המחובר.
        // הפעולה מקבלת את התמונה כמערך של בתים.
        public void SetProfileImage(byte[]? image)
        {
            // V13: אם למשתמש אין תמונה, משאירים כתובת ריקה.
            // בהמשך נציג במקומה את האות הראשונה של שם המשתמש.
            if (image == null || image.Length == 0)
            {
                ProfileImageUrl = string.Empty;
            }
            else
            {
                // V13: ממירים את מערך הבתים למחרוזת Base64
                // כדי שהדפדפן יוכל להציג את התמונה בתגית img.
                ProfileImageUrl =
                    "data:image/jpeg;base64," +
                    Convert.ToBase64String(image);
            }

            // V13: מודיעים לרכיבי האתר שהתמונה השתנתה,
            // כדי שהתמונה בסרגל העליון תתעדכן מיד.
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }


        // ניתוק המשתמש וניקוי פרטי ההתחברות.
        public void Logout()
        {
            UserId = 0;
            Username = string.Empty;
            Email = string.Empty;
            RoleId = 0;
            RoleName = string.Empty;

            // V13: מנקים את תמונת הפרופיל מהזיכרון בעת ההתנתקות.
            // התמונה עצמה נשארת שמורה בבסיס הנתונים.
            ProfileImageUrl = string.Empty;

            // מודיעים לרכיבים שהמשתמש התנתק.
            if (OnChange != null)
            {
                OnChange.Invoke();
            }
        }
    }
}