using System.Collections.Generic;
using System.Net.Mail;

namespace Model
{
    // V11 - מחלקה משותפת לבדיקת תקינות נתוני משתמש.
    // המחלקה משמשת גם את התצוגה וגם את השרת.
    // המחלקה אינה ניגשת לבסיס הנתונים.
    public static class UserValidator
    {
        // V11 - קבועים המגדירים את כללי התקינות.
        public const int UsernameMinLength = 3;
        public const int UsernameMaxLength = 20;
        public const int PasswordMinLength = 8;

        // V11 - בדיקת תקינות שם המשתמש.
        public static string ValidateUsername(string? username)
        {
            // בדיקה ששם המשתמש אינו ריק.
            if (string.IsNullOrWhiteSpace(username))
            {
                return "יש להקליד שם משתמש.";
            }

            // הסרת רווחים מתחילת שם המשתמש ומסופו.
            string value = username.Trim();

            // בדיקת אורך שם המשתמש.
            if (value.Length < UsernameMinLength ||
                value.Length > UsernameMaxLength)
            {
                return $"שם המשתמש צריך להכיל בין {UsernameMinLength} ל-{UsernameMaxLength} תווים.";
            }

            // מעבר על כל התווים בשם המשתמש.
            foreach (char c in value)
            {
                // בדיקה אם התו הוא אות באנגלית.
                bool isEnglishLetter =
                    (c >= 'a' && c <= 'z') ||
                    (c >= 'A' && c <= 'Z');

                // בדיקה אם התו הוא ספרה.
                bool isDigit = c >= '0' && c <= '9';

                // מותר להשתמש רק באותיות באנגלית,
                // ספרות וקו תחתון.
                if (!isEnglishLetter && !isDigit && c != '_')
                {
                    return "שם המשתמש יכול להכיל רק אותיות באנגלית, ספרות וקו תחתון.";
                }
            }

            // מחרוזת ריקה מציינת שהנתון תקין.
            return "";
        }

        // V11 - בדיקת תקינות כתובת האימייל.
        public static string ValidateEmail(string? email)
        {
            // בדיקה שהאימייל אינו ריק.
            if (string.IsNullOrWhiteSpace(email))
            {
                return "יש להקליד אימייל.";
            }

            // הסרת רווחים מתחילת הכתובת ומסופה.
            string value = email.Trim();

            // בדיקת מבנה האימייל באמצעות מחלקה מוכנה.
            if (!MailAddress.TryCreate(value, out MailAddress? address))
            {
                return "כתובת האימייל לא תקינה.";
            }

            // בדיקה שכל הטקסט שהוזן הוא כתובת האימייל.
            if (address.Address != value)
            {
                return "כתובת האימייל לא תקינה.";
            }

            // בדיקה שקיימת נקודה אחרי סימן השטרודל.
            int atIndex = value.IndexOf('@');

            if (value.IndexOf('.', atIndex) == -1)
            {
                return "כתובת האימייל לא תקינה.";
            }

            return "";
        }

        // V11 - בדיקת תקינות הסיסמה.
        public static string ValidatePassword(string? password)
        {
            // בדיקה שהסיסמה אינה ריקה.
            if (string.IsNullOrEmpty(password))
            {
                return "יש להקליד סיסמה.";
            }

            // בדיקת האורך המינימלי של הסיסמה.
            if (password.Length < PasswordMinLength)
            {
                return $"הסיסמה צריכה להכיל לפחות {PasswordMinLength} תווים.";
            }

            // משתנים המציינים אם נמצאו אות וספרה.
            bool hasLetter = false;
            bool hasDigit = false;

            // מעבר על כל התווים בסיסמה.
            foreach (char c in password)
            {
                if (char.IsLetter(c))
                {
                    hasLetter = true;
                }

                if (char.IsDigit(c))
                {
                    hasDigit = true;
                }
            }

            // הסיסמה חייבת להכיל לפחות אות אחת וספרה אחת.
            if (!hasLetter || !hasDigit)
            {
                return "הסיסמה צריכה להכיל לפחות אות אחת וספרה אחת.";
            }

            return "";
        }

        // V11 - בדיקת כל נתוני המשתמש.
        // הפעולה מחזירה רשימה של כל השגיאות שנמצאו.
        public static List<string> Validate(User user)
        {
            List<string> errors = new List<string>();

            // בדיקת שם המשתמש.
            string error = ValidateUsername(user.Username);

            if (error != "")
            {
                errors.Add(error);
            }

            // בדיקת האימייל.
            error = ValidateEmail(user.Email);

            if (error != "")
            {
                errors.Add(error);
            }

            // בדיקת הסיסמה.
            error = ValidatePassword(user.Password);

            if (error != "")
            {
                errors.Add(error);
            }

            // החזרת רשימת השגיאות.
            // אם הרשימה ריקה, כל הנתונים תקינים.
            return errors;
        }
    }
}
