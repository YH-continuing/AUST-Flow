using System;

namespace AUSTFlow
{
    /// <summary>
    /// 安徽理工大学校园网认证出口（运营商 / 身份）定义
    /// 完全对齐 10.255.0.19 新版认证网关（Dr.COM 4.3）前端配置
    /// </summary>
    public sealed class CarrierProfile
    {
        public string Id { get; private set; }
        public string DisplayName { get; private set; }
        public string Suffix { get; private set; }
        public int BusinessType { get; private set; }
        public string AccountLabel { get; private set; }
        public string PasswordLabel { get; private set; }
        public bool IsGuest { get; private set; }

        private CarrierProfile(string id, string displayName, string suffix, int businessType,
            string accountLabel, string passwordLabel, bool isGuest)
        {
            Id = id;
            DisplayName = displayName;
            Suffix = suffix;
            BusinessType = businessType;
            AccountLabel = accountLabel;
            PasswordLabel = passwordLabel;
            IsGuest = isGuest;
        }

        public static readonly CarrierProfile[] All = new CarrierProfile[]
        {
            new CarrierProfile("cmcc",   "学生移动出口",   "@cmcc",   1, "学(工)号", "密码",     false),
            new CarrierProfile("aust",   "学生电信出口",   "@aust",   1, "学(工)号", "密码",     false),
            new CarrierProfile("unicom", "学生联通出口",   "@unicom", 1, "学(工)号", "密码",     false),
            new CarrierProfile("jzg",    "教职工出口",     "@jzg",    1, "工号",     "密码",     false),
            new CarrierProfile("guest",  "访客 / 游客登录", "@guest",  2, "手机号",   "访客密码", true)
        };

        public static CarrierProfile FindByIdOrSuffix(string idOrSuffix)
        {
            if (!string.IsNullOrWhiteSpace(idOrSuffix))
            {
                string key = idOrSuffix.Trim();
                foreach (CarrierProfile p in All)
                {
                    if (string.Equals(p.Id, key, StringComparison.OrdinalIgnoreCase)
                        || string.Equals(p.Suffix, key, StringComparison.OrdinalIgnoreCase))
                    {
                        return p;
                    }
                }
            }
            return All[0];
        }

        public override string ToString()
        {
            return DisplayName + " (" + Suffix + ")";
        }
    }
}
