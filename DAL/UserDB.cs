using System.Data.Common;
using Model;
using MySql.Data.MySqlClient;

namespace DAL
{
    // מחלקה שאחראית על כל הפעולות של משתמשים מול בסיס הנתונים.
    // אין כאן לוגיקה של תצוגה או API - רק עבודה עם MySQL.
    public class UserDB
    {
        private readonly string connectionString;

        // מקבל את מחרוזת החיבור לבסיס הנתונים.
        public UserDB(string connectionString)
        {
            this.connectionString = connectionString;
        }


        // מוסיף משתמש חדש לטבלת Users ומחזיר את המזהה שנוצר לו.
        public async Task<int> AddUserAsync(User user)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            // התפקיד נשמר כ-RoleID ולא כטקסט.
            string sql =
                "INSERT INTO Users " +
                "(Username, Email, PasswordHash, RoleID, IsActive) " +
                "VALUES " +
                "(@Username, @Email, @Password, @RoleID, @IsActive);";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Username", user.Username);
            command.Parameters.AddWithValue("@Email", user.Email);

            // מגבבים את הסיסמה לפני שמירתה בבסיס הנתונים.
            command.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(user.Password));
            command.Parameters.AddWithValue("@RoleID", user.RoleID);
            command.Parameters.AddWithValue("@IsActive", user.IsActive);

            await command.ExecuteNonQueryAsync();

            // V10: שומרים את המזהה שנוצר למשתמש החדש.
            int newUserId = (int)command.LastInsertedId;

            // V10: הודעה על הרשמה מוצלחת.
            Console.WriteLine($"[Register] New user added: {user.Username} (id {newUserId}, role ID {user.RoleID})");

            return newUserId;
        }


        // בודק האם שם משתמש כבר קיים במערכת.
        public async Task<bool> UsernameExistsAsync(string username)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT COUNT(*) FROM Users WHERE Username = @Username;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Username", username);

            int count =
                Convert.ToInt32(await command.ExecuteScalarAsync());

            return count > 0;
        }


        // בודק האם כתובת אימייל כבר קיימת במערכת.
        public async Task<bool> EmailExistsAsync(string email)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT COUNT(*) FROM Users WHERE Email = @Email;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Email", email);

            int count =
                Convert.ToInt32(await command.ExecuteScalarAsync());

            return count > 0;
        }


        // בודק פרטי כניסה של משתמש.
        // משתמשים ב-JOIN כדי לקבל את שם התפקיד מטבלת Roles.
        public async Task<User?> CheckLoginAsync(
            string username,
            string password)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT " +
                "u.UserID, " +
                "u.Username, " +
                "u.Email, " +
                "u.PasswordHash, " +
                "u.RoleID, " +
                "r.RoleName AS Role, " +
                "u.IsActive, " +
                "u.CreatedAt " +
                "FROM Users u " +
                "INNER JOIN Roles r ON u.RoleID = r.RoleID " +
                "WHERE u.Username = @Username " +
                "AND u.IsActive = TRUE;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Username", username);

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                // V10: לא נמצא משתמש פעיל עם שם המשתמש שהוקלד.
                Console.WriteLine($"[Login] Failed, username not found or inactive: {username}");

                return null;
            }

            User user = ReadUser(reader);

            // בודקים אם הסיסמה שהוקלדה מתאימה לגיבוב ששמור בבסיס הנתונים.
            if (!BCrypt.Net.BCrypt.Verify(password, user.Password))
            {
                // V10: הודעה על סיסמה שגויה, בלי להדפיס את הסיסמה.
                Console.WriteLine($"[Login] Failed, wrong password: {username}");

                return null;
            }

            // V10: הודעה על התחברות מוצלחת הכוללת שם משתמש ותפקיד.
            Console.WriteLine($"[Login] Success: {user.Username} ({user.Role})");

            return user;
        }


        // מחזיר משתמש לפי המזהה שלו.
        // שם התפקיד מגיע מטבלת Roles בעזרת JOIN.
        public async Task<User?> GetUserByIdAsync(int id)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT " +
                "u.UserID, " +
                "u.Username, " +
                "u.Email, " +
                "u.PasswordHash, " +
                "u.RoleID, " +
                "r.RoleName AS Role, " +
                "u.IsActive, " +
                "u.CreatedAt " +
                "FROM Users u " +
                "INNER JOIN Roles r ON u.RoleID = r.RoleID " +
                "WHERE u.UserID = @UserID;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@UserID", id);

            using var reader = await command.ExecuteReaderAsync();

            if (!await reader.ReadAsync())
            {
                // V10: הודעה כאשר לא נמצא משתמש עם המזהה המבוקש.
                Console.WriteLine($"[Users] No user with id {id}");

                return null;
            }

            // V10: הודעה על שליפה מוצלחת לפי מזהה.
            Console.WriteLine($"[Users] Read user by id {id}");

            return ReadUser(reader);
        }


        // מחזיר את כל המשתמשים במערכת.
        // JOIN מאפשר להחזיר את שם התפקיד במקום רק את RoleID.
        public async Task<List<User>> GetAllUsersAsync()
        {
            List<User> users = new List<User>();

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT " +
                "u.UserID, " +
                "u.Username, " +
                "u.Email, " +
                "u.PasswordHash, " +
                "u.RoleID, " +
                "r.RoleName AS Role, " +
                "u.IsActive, " +
                "u.CreatedAt " +
                "FROM Users u " +
                "INNER JOIN Roles r ON u.RoleID = r.RoleID " +
                "ORDER BY u.UserID;";

            using var command = new MySqlCommand(sql, connection);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                users.Add(ReadUser(reader));
            }

            // V10: הודעה על מספר המשתמשים שנשלפו מבסיס הנתונים.
            Console.WriteLine($"[Users] Read {users.Count} users");

            return users;
        }


        // סופר כמה משתמשים קיימים בכל תפקיד.
        // שם התפקיד נלקח מטבלת Roles בעזרת JOIN.
        public async Task<Dictionary<string, int>> CountUsersByRoleAsync()
        {
            Dictionary<string, int> result =
                new Dictionary<string, int>();

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "SELECT " +
                "r.RoleName AS Role, " +
                "COUNT(*) AS UserCount " +
                "FROM Users u " +
                "INNER JOIN Roles r ON u.RoleID = r.RoleID " +
                "GROUP BY r.RoleID, r.RoleName;";

            using var command = new MySqlCommand(sql, connection);

            using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                string role =
                    Convert.ToString(reader["Role"])!;

                int count =
                    Convert.ToInt32(reader["UserCount"]);

                result[role] = count;
            }

            // V10: הודעה על סיום ספירת המשתמשים לפי תפקיד.
            Console.WriteLine("[Users] Counted users by role");

            return result;
        }


        // משנה את התפקיד של משתמש.
        // מקבלים את שם התפקיד, מוצאים את RoleID המתאים בטבלת Roles,
        // ושומרים את המזהה בטבלת Users.
        public async Task<bool> UpdateUserRoleAsync(
            int userId,
            string role)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "UPDATE Users " +
                "SET RoleID = (" +
                "SELECT RoleID " +
                "FROM Roles " +
                "WHERE RoleName = @Role" +
                ") " +
                "WHERE UserID = @UserID;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Role", role);
            command.Parameters.AddWithValue("@UserID", userId);

            int rows =
                await command.ExecuteNonQueryAsync();

            // V10: הודעה בהתאם לתוצאת פעולת שינוי התפקיד.
            if (rows > 0)
            {
                Console.WriteLine($"[Users] Role of user {userId} changed to {role}");
            }
            else
            {
                Console.WriteLine($"[Users] Role change failed: no rows affected for user {userId}");
            }

            return rows > 0;
        }


        // משנה את הסיסמה של משתמש קיים.
        public async Task<bool> UpdatePasswordAsync(
            int userId,
            string password)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "UPDATE Users " +
                "SET PasswordHash = @Password " +
                "WHERE UserID = @UserID;";

            using var command = new MySqlCommand(sql, connection);

            // מגבבים את הסיסמה החדשה לפני עדכונה בבסיס הנתונים.
            command.Parameters.AddWithValue("@Password", BCrypt.Net.BCrypt.HashPassword(password));

            command.Parameters.AddWithValue("@UserID", userId);

            int rows =
                await command.ExecuteNonQueryAsync();

            // V10: הודעה על תוצאת העדכון, ללא הדפסת סיסמה או גיבוב.
            if (rows > 0)
            {
                Console.WriteLine($"[Users] Password of user {userId} updated");
            }
            else
            {
                Console.WriteLine($"[Users] Password update failed: no rows affected for user {userId}");
            }

            return rows > 0;
        }


        // משנה את כתובת האימייל של משתמש קיים.
        public async Task<bool> UpdateEmailAsync(
            int userId,
            string email)
        {
            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            string sql =
                "UPDATE Users " +
                "SET Email = @Email " +
                "WHERE UserID = @UserID;";

            using var command = new MySqlCommand(sql, connection);

            command.Parameters.AddWithValue("@Email", email);
            command.Parameters.AddWithValue("@UserID", userId);

            int rows =
                await command.ExecuteNonQueryAsync();

            // V10: הודעה בהתאם לתוצאת עדכון כתובת האימייל.
            if (rows > 0)
            {
                Console.WriteLine($"[Users] Email of user {userId} changed to {email}");
            }
            else
            {
                Console.WriteLine($"[Users] Email update failed: no rows affected for user {userId}");
            }

            return rows > 0;
        }


        // V12: משנה את מצב המשתמש לפעיל או ללא פעיל.
        // במקום למחוק משתמש, מעדכנים את העמודה IsActive.
        // כך שומרים על כל הנתונים וההיסטוריה של המשתמש.
        public async Task<bool> SetUserActiveAsync(
            int userId,
            bool isActive)
        {
            string sql =
                "UPDATE Users SET IsActive = @IsActive WHERE UserID = @UserID;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);

            // V12: מעבירים את המצב החדש ואת מזהה המשתמש לשאילתה.
            command.Parameters.AddWithValue("@IsActive", isActive);
            command.Parameters.AddWithValue("@UserID", userId);

            // V12: בודקים האם עודכנה שורה בבסיס הנתונים.
            bool updated = await command.ExecuteNonQueryAsync() > 0;

            // V12: מציגים הודעה בקונסולה בהתאם לתוצאת הפעולה.
            if (updated)
            {
                Console.WriteLine($"[Users] User {userId} active = {isActive}");
            }
            else
            {
                Console.WriteLine($"[Users] Active change failed: no user with id {userId}");
            }

            return updated;
        }


        // V13: שומרים את תמונת הפרופיל של משתמש לפי המזהה שלו.
        // התמונה מגיעה כמערך בתים ונשמרת בעמודה ProfileImage מסוג MEDIUMBLOB.
        public async Task<bool> UpdateProfileImageAsync(
            int userId,
            byte[] image)
        {
            string sql =
                "UPDATE Users SET ProfileImage = @Image WHERE UserID = @UserID;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);

            // V13: מעבירים את התמונה ואת מזהה המשתמש כפרמטרים לשאילתה.
            command.Parameters.AddWithValue("@Image", image);
            command.Parameters.AddWithValue("@UserID", userId);

            // V13: בודקים אם העדכון הצליח.
            bool updated = await command.ExecuteNonQueryAsync() > 0;

            if (updated)
            {
                Console.WriteLine($"[Users] Profile image of user {userId} saved");
            }
            else
            {
                Console.WriteLine($"[Users] Profile image update failed: no rows affected for user {userId}");
            }

            return updated;
        }


        // V13: שולפים את התמונה בנפרד כדי שדף ניהול המשתמשים
        // לא יטען את התמונות של כל המשתמשים בכל פעם שמציגים את הרשימה.
        public async Task<byte[]?> GetProfileImageAsync(int userId)
        {
            string sql =
                "SELECT ProfileImage FROM Users WHERE UserID = @UserID;";

            using var connection = new MySqlConnection(connectionString);
            await connection.OpenAsync();

            using var command = new MySqlCommand(sql, connection);
            command.Parameters.AddWithValue("@UserID", userId);

            // V13: השאילתה מחזירה ערך אחד בלבד, תמונת הפרופיל של המשתמש.
            object? result = await command.ExecuteScalarAsync();

            // V13: אם המשתמש לא נמצא, התוצאה היא null.
            // אם המשתמש קיים אבל אין לו תמונה, התוצאה היא DBNull.Value.
            if (result == null || result == DBNull.Value)
            {
                return null;
            }

            // V13: מחזירים את התמונה כמערך בתים.
            return (byte[])result;
        }


        // הופך את השורה שחזרה מ-MySQL לעצם User.
        // RoleID מגיע מ-Users ושם התפקיד מגיע מ-Roles דרך ה-JOIN.
        private static User ReadUser(DbDataReader reader)
        {
            return new User(
                Convert.ToInt32(reader["UserID"]),
                Convert.ToString(reader["Username"])!,
                Convert.ToString(reader["Email"])!,
                Convert.ToString(reader["PasswordHash"])!,
                Convert.ToInt32(reader["RoleID"]),
                Convert.ToString(reader["Role"])!,
                Convert.ToBoolean(reader["IsActive"]),
                Convert.ToDateTime(reader["CreatedAt"])
            );
        }
    }
}