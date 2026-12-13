using System;
using System.Collections.Generic;
using System.Globalization;

namespace CourseStudentRegistration.Services
{
    /// <summary>All texts of the program in Dari (Afghanistan), Pashto and English.</summary>
    public static class L
    {
        public const string Dari = "fa-AF", Pashto = "ps-AF", English = "en";
        public static string Language { get; private set; }
        public static bool IsRtl { get { return Language != English; } }

        private static readonly Dictionary<string, string[]> Map = new Dictionary<string, string[]>();

        static L() { Language = Dari; Fill(); }

        public static void SetLanguage(string code)
        {
            Language = code == Pashto || code == English ? code : Dari;
        }

        public static IEnumerable<string> Keys { get { return Map.Keys; } }
        public static string Get(string key, string lang)
        {
            string[] v;
            if (!Map.TryGetValue(key, out v)) return key;
            int i = lang == Pashto ? 1 : (lang == English ? 2 : 0);
            return string.IsNullOrEmpty(v[i]) ? v[2] : v[i];
        }

        public static string T(string key) { return Get(key, Language); }
        public static string Fmt(string key, params object[] args) { return string.Format(CultureInfo.InvariantCulture, T(key), args); }

        private static void A(string key, string fa, string ps, string en) { Map[key] = new[] { fa, ps, en }; }

        private static void Fill()
        {
            A("app_name", "مدیریت کورس‌ها", "د کورسونو مدیریت", "Course Manager");
            A("version", "نسخه", "نسخه", "Version");

            // navigation
            A("nav_dashboard", "بالانس نهایی", "وروستی بالانس", "Final Balance");
            A("nav_enroll", "ثبت نام شاگرد", "د زده کوونکي نوم لیکنه", "Student Registration");
            A("nav_students", "شاگردان", "زده کوونکي", "Students");
            A("nav_courses", "کورس ها", "کورسونه", "Courses");
            A("nav_payments", "پرداخت ها", "تادیات", "Payments");
            A("nav_reports", "گزارشات", "راپورونه", "Reports");
            A("nav_settings", "تنظیمات", "تنظیمات", "Settings");

            // buttons
            A("btn_add_course", "افزودن کورس", "کورس زیاتول", "Add course");
            A("btn_backup", "پشتیبان‌گیری", "د پشتیبان نسخې اخیستل", "Create backup");
            A("btn_cancel", "لغو", "لغوه کول", "Cancel");
            A("btn_clear", "پاک کردن فیلدها", "ډګرونه پاکول", "Clear fields");
            A("btn_close", "بستن", "تړل", "Close");
            A("btn_course_students", "شاگردان کورس", "د کورس زده کوونکي", "Course students");
            A("btn_delete", "حذف", "ړنګول", "Delete");
            A("btn_edit", "ویرایش", "سمول", "Edit");
            A("btn_export", "ذخیره در فایل (CSV)", "په فایل کې خوندي کول (CSV)", "Export (CSV)");
            A("btn_migrate", "انتقال اطلاعات قبلی", "د پخوانیو معلوماتو لیږدول", "Import old data");
            A("btn_migrate_start", "شروع انتقال", "لیږد پیلول", "Start import");
            A("btn_new_payment", "ثبت پرداخت جدید", "نوې تادیه ثبتول", "New payment");
            A("btn_no", "نخیر", "نه", "No");
            A("btn_ok", "تایید", "ښه", "OK");
            A("btn_print", "چاپ", "چاپ", "Print");
            A("btn_profile", "مشخصات", "مشخصات", "Profile");
            A("btn_reset_filters", "پاک کردن فیلترها", "فلترونه پاکول", "Reset filters");
            A("btn_restore", "بازیابی اطلاعات", "د معلوماتو بیرته راوستل", "Restore data");
            A("btn_save", "ذخیره", "خوندي کول", "Save");
            A("btn_save_rate", "ذخیره نرخ", "نرخ خوندي کول", "Save rate");
            A("btn_search", "جستجو", "لټون", "Search");
            A("btn_set_currency", "تعیین ارز", "د اسعارو ټاکل", "Set currency");
            A("btn_show_report", "نمایش گزارش", "راپور ښودل", "Show report");
            A("btn_toggle_active", "فعال / غیرفعال", "فعال / غیر فعال", "Activate / Deactivate");
            A("btn_yes", "بلی", "هو", "Yes");
            A("yes", "بلی", "هو", "Yes");
            A("no", "نخیر", "نه", "No");

            // columns
            A("col_active", "فعال", "فعال", "Active");
            A("col_address", "آدرس", "پته", "Address");
            A("col_amount", "مبلغ", "مقدار", "Amount");
            A("col_course", "کورس", "کورس", "Course");
            A("col_courses_count", "تعداد کورس‌ها", "د کورسونو شمېر", "Courses");
            A("col_currency", "ارز", "اسعار", "Currency");
            A("col_date", "تاریخ", "نېټه", "Date");
            A("col_description", "توضیحات", "تشریحات", "Description");
            A("col_discount", "تخفیف", "تخفیف", "Discount");
            A("col_duration", "مدت (ماه)", "موده (میاشتې)", "Duration (months)");
            A("col_enrollments_count", "تعداد ثبت نام‌ها", "د نوم لیکنو شمېر", "Enrollments");
            A("col_equivalent", "معادل", "معادل", "Equivalent");
            A("col_father", "نام پدر", "د پلار نوم", "Father name");
            A("col_fee", "فیس", "فیس", "Fee");
            A("col_in_display", "مبلغ به ارز نمایشی", "په ښودل شوو اسعارو کې", "In display currency");
            A("col_notes", "توضیحات", "تشریحات", "Notes");
            A("col_paid", "پرداخت شده", "تادیه شوي", "Paid");
            A("col_payments_count", "تعداد پرداخت‌ها", "د تادیاتو شمېر", "Payments");
            A("col_period", "زمان", "وخت", "Period");
            A("col_phone", "شماره تماس", "د اړیکې شمېره", "Phone");
            A("col_rate", "نرخ", "نرخ", "Rate");
            A("col_received_afn", "عواید به افغانی", "په افغانیو عواید", "Received (AFN)");
            A("col_received_usd", "عواید به دالر", "په ډالرو عواید", "Received (USD)");
            A("col_remaining", "باقی داری", "پاتې پیسې", "Balance due");
            A("col_student", "شاگرد", "زده کوونکی", "Student");
            A("col_students_count", "تعداد شاگردان", "د زده کوونکو شمېر", "Students");
            A("col_total", "مجموع", "ټولیز", "Total");

            // confirmations
            A("confirm_delete_course", "این کورس حذف شود؟", "دا کورس ړنګ شي؟", "Delete this course?");
            A("confirm_delete_payment", "این پرداخت حذف شود؟ این کار برگشت ندارد.", "دا تادیه ړنګه شي؟ دا کار بیرته نه کېږي.", "Delete this payment? This cannot be undone.");
            A("confirm_delete_student", "اطلاعات این شاگرد حذف شود؟", "د دې زده کوونکي معلومات ړنګ شي؟", "Delete this student?");
            A("confirm_discard", "معلومات وارد شده پاک شود؟", "ننوتل شوي معلومات پاک شي؟", "Discard the entered data?");
            A("confirm_edit_course_fee", "تغییر فیس کورس بر ثبت نام‌های قبلی اثر نمی‌کند. ادامه دهید؟", "د کورس د فیس بدلون پخوانیو نوم لیکنو ته اغېز نه کوي. دوام ورکړو؟", "Changing the course fee does not change existing enrollments. Continue?");
            A("confirm_overpay", "مبلغ پرداخت از باقی داری بیشتر است. ادامه دهید؟", "د تادیې مقدار له پاتې پیسو څخه زیات دی. دوام ورکړو؟", "The payment is more than the balance due. Continue?");
            A("confirm_rate", "نرخ جدید فقط برای ثبت‌های جدید استفاده می‌شود. سوابق گذشته تغییر نمی‌کنند. ذخیره شود؟", "نوی نرخ یوازې نوو ثبتونو ته کارول کېږي. پخواني ثبتونه نه بدلېږي. خوندي شي؟", "The new rate is used only for new records. Past records do not change. Save it?");
            A("confirm_restore", "با بازیابی، اطلاعات فعلی با اطلاعات نسخه پشتیبان عوض می‌شود. پیش از آن یک نسخه از اطلاعات فعلی ذخیره می‌شود. ادامه دهید؟", "د بیرته راوستلو سره اوسني معلومات د پشتیبان نسخې په معلوماتو بدلېږي. مخکې له دې د اوسنیو معلوماتو یوه نسخه خوندي کېږي. دوام ورکړو؟", "Restoring replaces the current data with the backup. A copy of the current data is saved first. Continue?");
            A("confirm_set_currency", "ارز انتخاب شده برای این ثبت نام و پرداخت‌های قدیمی آن ثبت می‌شود. ادامه دهید؟", "ټاکل شوي اسعار دې نوم لیکنې او د هغې زړو تادیاتو ته ثبتېږي. دوام ورکړو؟", "The chosen currency will be saved for this enrollment and its old payments. Continue?");

            // currencies
            A("cur_afn", "افغانی (AFN)", "افغانۍ (AFN)", "Afghani (AFN)");
            A("cur_afn_short", "افغانی", "افغانۍ", "AFN");
            A("cur_usd", "دالر (USD)", "ډالر (USD)", "US Dollar (USD)");
            A("cur_usd_short", "دالر", "ډالر", "USD");
            A("cur_unknown", "نامشخص (قدیمی)", "نامعلوم (زوړ)", "Unknown (old)");

            // dashboard
            A("dash_chart", "پرداخت‌ها در شش ماه اخیر", "په وروستیو شپږو میاشتو کې تادیات", "Payments in the last 6 months");
            A("dash_courses", "تعداد کل کورس‌ها", "د ټولو کورسونو شمېر", "Total courses");
            A("dash_enrollments", "تعداد کل ثبت نام‌ها", "د ټولو نوم لیکنو شمېر", "Total enrollments");
            A("dash_finance", "وضعیت کلی مالی", "ټولیز مالي حالت", "Financial overview");
            A("dash_legacy_note", "{0} ثبت نام قدیمی با ارز نامشخص در مجموع‌ها شامل نیست.", "{0} زړې نوم لیکنې د نامعلومو اسعارو سره په ټولو کې شامل نه دي.", "{0} old enrollment(s) with unknown currency are not included in the totals.");
            A("dash_paid", "مجموع پرداخت ها", "د ټولو تادیاتو مجموعه", "Total payments");
            A("dash_rate", "نرخ دالر", "د ډالر نرخ", "Dollar rate");
            A("dash_recent_enrollments", "آخرین ثبت نام‌ها", "وروستۍ نوم لیکنې", "Latest enrollments");
            A("dash_recent_payments", "آخرین پرداخت‌ها", "وروستۍ تادیات", "Latest payments");
            A("dash_remaining", "مجموع باقی داری", "د ټولو پاتې پیسو مجموعه", "Total balance due");
            A("dash_students", "تعداد کل شاگردان", "د ټولو زده کوونکو شمېر", "Total students");

            // dialogs
            A("dlg_course_students", "شاگردان کورس", "د کورس زده کوونکي", "Course students");
            A("dlg_edit_course", "ویرایش کورس", "د کورس سمون", "Edit course");
            A("dlg_edit_student", "ویرایش اطلاعات شاگرد", "د زده کوونکي د معلوماتو سمون", "Edit student");
            A("dlg_new_course", "افزودن کورس جدید", "نوی کورس زیاتول", "New course");
            A("dlg_new_payment", "ثبت پرداخت جدید", "نوې تادیه ثبتول", "New payment");
            A("dlg_profile", "مشخصات شاگرد", "د زده کوونکي مشخصات", "Student profile");
            A("equiv", "معادل", "معادل", "Equivalent");

            // errors
            A("err_already_enrolled", "این شاگرد قبلاً در همین کورس ثبت نام شده است.", "دا زده کوونکی مخکې په همدې کورس کې نوم لیکل شوی دی.", "This student is already enrolled in this course.");
            A("err_amount_invalid", "مبلغ پرداخت باید بزرگتر از صفر باشد.", "د تادیې مقدار باید له صفر څخه ډیر وي.", "The payment amount must be greater than zero.");
            A("err_backup_failed", "پشتیبان‌گیری انجام نشد.", "د پشتیبان نسخې اخیستل ونه شول.", "The backup could not be created.");
            A("err_course_duplicate", "کورسی با همین نام قبلاً ثبت شده است.", "په همدې نوم کورس مخکې ثبت شوی دی.", "A course with this name already exists.");
            A("err_course_has_records", "این کورس ثبت نام و سوابق مالی دارد و حذف شده نمی‌تواند. می‌توانید آن را غیرفعال کنید.", "دا کورس نوم لیکنې او مالي سوابق لري او نه ړنګېدای شي. تاسو یې غیر فعالولی شئ.", "This course has enrollments and financial records and cannot be deleted. You can deactivate it instead.");
            A("err_currency_required", "نوع ارز را انتخاب کنید.", "د اسعارو ډول وټاکئ.", "Choose a currency.");
            A("err_enrollment_missing", "ثبت نام پیدا نشد.", "نوم لیکنه ونه موندل شوه.", "The enrollment was not found.");
            A("err_legacy_connect", "اتصال به دیتابیس قبلی (SQL Server) ممکن نشد.", "له پخوانۍ ډېټابېس (SQL Server) سره اړیکه ونه شوه.", "Could not connect to the old database (SQL Server).");
            A("err_legacy_currency_first", "ارز این ثبت نام قدیمی مشخص نیست. نخست در مشخصات شاگرد، ارز را تعیین کنید.", "د دې زړې نوم لیکنې اسعار نامعلوم دي. لومړی د زده کوونکي په مشخصاتو کې اسعار وټاکئ.", "The currency of this old enrollment is unknown. Set it first in the student profile.");
            A("err_rate_invalid", "نرخ باید بزرگتر از صفر باشد.", "نرخ باید له صفر څخه ډیر وي.", "The rate must be greater than zero.");
            A("err_restore_invalid", "فایل انتخاب شده یک نسخه پشتیبان معتبر نیست.", "ټاکل شوې فایل معتبره پشتیبان نسخه نه ده.", "The selected file is not a valid backup.");
            A("err_student_duplicate", "شاگردی با همین نام، نام پدر و شماره تماس قبلاً ثبت شده است.", "په همدې نوم، د پلار نوم او شمېرې زده کوونکی مخکې ثبت شوی دی.", "A student with the same name, father name and phone already exists.");
            A("err_student_has_records", "این شاگرد ثبت نام و سوابق مالی دارد و حذف شده نمی‌تواند.", "دا زده کوونکی نوم لیکنې او مالي سوابق لري او نه ړنګېدای شي.", "This student has enrollments and financial records and cannot be deleted.");
            A("err_unexpected", "یک خطای غیرمنتظره رخ داد.", "ناڅاپي تېروتنه رامنځته شوه.", "An unexpected error occurred.");

            // fields
            A("f_address", "آدرس", "پته", "Address");
            A("f_balance", "باقی داری", "پاتې پیسې", "Balance due");
            A("f_course", "انتخاب کورس", "کورس وټاکئ", "Course");
            A("f_course_name", "نام کورس", "د کورس نوم", "Course name");
            A("f_currency", "نوع ارز", "د اسعارو ډول", "Currency");
            A("f_description", "توضیحات کورس", "د کورس تشریحات", "Course description");
            A("f_discount", "تخفیف", "تخفیف", "Discount");
            A("f_duration", "مدت کورس (ماه)", "د کورس موده (میاشتې)", "Course duration (months)");
            A("f_enroll_date", "تاریخ ثبت نام", "د نوم لیکنې نېټه", "Enrollment date");
            A("f_father_name", "نام پدر", "د پلار نوم", "Father name");
            A("f_fee", "فیس کورس", "د کورس فیس", "Course fee");
            A("f_notes", "توضیحات", "تشریحات", "Notes");
            A("f_paid", "مبلغ پرداخت شده", "تادیه شوې پیسې", "Amount paid");
            A("f_pay_amount", "مبلغ پرداخت", "د تادیې مقدار", "Payment amount");
            A("f_pay_date", "تاریخ پرداخت", "د تادیې نېټه", "Payment date");
            A("f_phone", "شماره تماس", "د اړیکې شمېره", "Phone number");
            A("f_rate_usd", "نرخ تبدیل (۱ دالر = چند افغانی)", "د تبدیلۍ نرخ (۱ ډالر = څو افغانۍ)", "Exchange rate (1 USD = ? AFN)");
            A("f_student", "شاگرد", "زده کوونکی", "Student");
            A("f_student_name", "نام شاگرد", "د زده کوونکي نوم", "Student name");

            // filters
            A("flt_all", "همه", "ټول", "All");
            A("flt_from", "از تاریخ", "له نېټې", "From date");
            A("flt_to", "تا تاریخ", "تر نېټې", "To date");
            A("flt_has_balance", "دارای باقی داری", "پاتې پیسې لري", "Has balance due");
            A("flt_no_balance", "بدون باقی داری", "پاتې پیسې نه لري", "No balance due");

            A("legacy", "(قدیمی)", "(زوړ)", "(old)");
            A("legacy_currency_help", "این ثبت نام از نسخه قبلی منتقل شده و ارز آن ثبت نبود. ارز درست را خودتان انتخاب کنید؛ برنامه حدس نمی‌زند.", "دا نوم لیکنه له پخوانۍ نسخې راوړل شوې او اسعار یې نه وو ثبت. سم اسعار پخپله وټاکئ؛ برنامه اټکل نه کوي.", "This enrollment came from the old version and its currency was never saved. Choose the correct currency yourself; the program does not guess.");
            A("migrate_done", "انتقال تمام شد.\nپیدا شده: {0}\nشاگرد جدید: {1}\nکورس جدید: {2}\nثبت نام: {3}\nپرداخت: {4}\nنادیده گرفته شده (تکراری یا ناقص): {5}", "لیږد پای ته ورسید.\nموندل شوي: {0}\nنوي زده کوونکي: {1}\nنوي کورسونه: {2}\nنوم لیکنې: {3}\nتادیات: {4}\nپرېښودل شوي (تکراري یا ناقص): {5}", "Import finished.\nFound: {0}\nNew students: {1}\nNew courses: {2}\nEnrollments: {3}\nPayments: {4}\nSkipped (duplicate or incomplete): {5}");
            A("migrate_help", "این بخش اطلاعات نسخه قبلی برنامه را از SQL Server می‌خواند و به دیتابیس جدید منتقل می‌کند. اطلاعات قبلی تغییر نمی‌کند و ثبت تکراری ساخته نمی‌شود. ارز مبلغ‌های قدیمی نامشخص ثبت می‌شود. رشته اتصال:", "دا برخه د برنامې د پخوانۍ نسخې معلومات له SQL Server څخه لولي او نوي ډېټابېس ته یې لېږدوي. پخواني معلومات نه بدلېږي او تکراري ثبت نه جوړېږي. د زړو پیسو اسعار نامعلوم ثبتېږي. د اړیکې کرښه:", "This reads the data of the old version from SQL Server and copies it into the new database. The old data is not changed and no duplicates are created. The currency of old amounts is saved as unknown. Connection string:");
            A("msg_confirm_title", "تایید", "تایید", "Confirm");
            A("msg_error_title", "خطا", "تېروتنه", "Error");
            A("no_enrollments_yet", "هنوز هیچ ثبت نامی وجود ندارد. نخست شاگرد را ثبت نام کنید.", "تر اوسه هېڅ نوم لیکنه نشته. لومړی زده کوونکی نوم ولیکئ.", "There are no enrollments yet. Register a student first.");

            // ok messages
            A("ok_backup", "نسخه پشتیبان ذخیره شد:", "پشتیبان نسخه خوندي شوه:", "Backup saved:");
            A("ok_deleted", "حذف شد.", "ړنګ شو.", "Deleted.");
            A("ok_enrolled", "شاگرد ثبت نام شد.", "زده کوونکی نوم لیکل شو.", "The student was registered.");
            A("ok_enrolled_existing", "این شاگرد از قبل ثبت بود و حالا در کورس ثبت نام شد.", "دا زده کوونکی مخکې ثبت وو او اوس په کورس کې نوم لیکل شو.", "This student already existed and is now enrolled in the course.");
            A("ok_exported", "فایل ذخیره شد.", "فایل خوندي شو.", "File saved.");
            A("ok_restore", "اطلاعات بازیابی شد. نسخه پیشین در این مسیر ذخیره است:", "معلومات بیرته راوړل شول. پخوانۍ نسخه په دې لار کې خوندي ده:", "Data restored. The previous data is saved here:");
            A("ok_saved", "ذخیره شد.", "خوندي شو.", "Saved.");
            A("page", "صفحه", "پاڼه", "Page");
            A("prof_enrollments", "ثبت نام‌ها", "نوم لیکنې", "Enrollments");
            A("prof_payments", "پرداخت‌ها", "تادیات", "Payments");

            // reports
            A("rep_balances", "گزارشات باقی داری", "د پاتې پیسو راپورونه", "Balance due reports");
            A("rep_count", "تعداد", "شمېر", "Count");
            A("rep_courses", "گزارشات کورس ها", "د کورسونو راپورونه", "Course reports");
            A("rep_daily", "گزارشات روزانه", "ورځني راپورونه", "Daily reports");
            A("rep_enrollments", "گزارشات ثبت نام ها", "د نوم لیکنو راپورونه", "Enrollment reports");
            A("rep_monthly", "گزارشات ماهانه", "میاشتني راپورونه", "Monthly reports");
            A("rep_payments", "گزارشات پرداخت ها", "د تادیاتو راپورونه", "Payment reports");
            A("rep_revenue", "گزارشات عواید", "د عوایدو راپورونه", "Revenue reports");
            A("rep_students", "گزارشات شاگردان", "د زده کوونکو راپورونه", "Student reports");
            A("rep_type", "نوع گزارش", "د راپور ډول", "Report type");
            A("rep_yearly", "گزارشات سالانه", "کلني راپورونه", "Yearly reports");
            A("select_row", "یک ردیف را انتخاب کنید.", "یو ردیف وټاکئ.", "Select a row first.");

            // settings
            A("set_about", "درباره برنامه", "د برنامې په اړه", "About");
            A("set_appearance", "تنظیمات ظاهری", "د ښکارېدو تنظیمات", "Appearance");
            A("set_currency", "ارز و نرخ دالر", "اسعار او د ډالر نرخ", "Currency and dollar rate");
            A("set_data", "پشتیبان‌گیری و بازیابی", "پشتیبان نسخه او بیرته راوستل", "Backup and restore");
            A("set_data_path", "محل ذخیره اطلاعات", "د معلوماتو د ساتلو ځای", "Data location");
            A("set_display_currency", "ارز نمایش مجموع‌ها", "د مجموعو د ښودلو اسعار", "Currency for totals");
            A("set_font_large", "بزرگ", "لوی", "Large");
            A("set_font_normal", "معمولی", "عادي", "Normal");
            A("set_font_size", "اندازه نوشته‌ها", "د لیکنو اندازه", "Text size");
            A("set_language", "تغییر زبان", "ژبه بدلول", "Language");
            A("set_language_label", "زبان برنامه", "د برنامې ژبه", "Program language");
            A("set_offline_note", "این برنامه کاملاً آفلاین کار می‌کند.", "دا برنامه په بشپړه توګه آفلاین کار کوي.", "This program works completely offline.");
            A("set_rate_label", "نرخ دالر (۱ دالر = چند افغانی)", "د ډالر نرخ (۱ ډالر = څو افغانۍ)", "Dollar rate (1 USD = ? AFN)");
            A("set_rate_note", "تغییر نرخ فقط روی ثبت‌های جدید اثر دارد؛ مبلغ پرداخت‌های گذشته تغییر نمی‌کند.", "د نرخ بدلون یوازې نوو ثبتونو ته اغېز کوي؛ د پخوانیو تادیاتو مقدار نه بدلېږي.", "A new rate only affects new records; past payments do not change.");
            A("sum_fee", "مجموع فیس", "د فیس مجموعه", "Total fees");
            A("sum_paid", "مجموع پرداخت شده", "د تادیه شوو مجموعه", "Total paid");
            A("sum_payments", "مجموع پرداخت ها", "د تادیاتو مجموعه", "Total payments");
            A("sum_remaining", "مجموع باقی داری", "د پاتې پیسو مجموعه", "Total balance due");
            A("sum_revenue", "مجموع عواید", "د عوایدو مجموعه", "Total revenue");

            // new design texts
            A("tagline", "شاگردان و کورس ها", "زده کوونکي او کورسونه", "Students & courses");
            A("sub_dashboard", "نمای کلی وضعیت مالی و فعالیت‌های اخیر", "د مالي حالت او وروستیو فعالیتونو لنډ کتنه", "Overview of finances and recent activity");
            A("sub_enroll", "معلومات شاگرد را وارد کنید و او را در یک کورس ثبت نام کنید", "د زده کوونکي معلومات ولیکئ او په کورس کې یې نوم ثبت کړئ", "Enter the student's details and enroll them in a course");
            A("sub_students", "جستجو، ویرایش و دیدن سوابق شاگردان", "د زده کوونکو لټون، سمون او سوابق", "Search, edit and view student records");
            A("sub_courses", "کورس ها، فیس و مدت آنها", "کورسونه، فیس او موده یې", "Courses, their fees and duration");
            A("sub_payments", "ثبت پرداخت‌ها و دیدن باقی داری", "د تادیاتو ثبت او د پاتې پیسو کتل", "Record payments and see what is still due");
            A("sub_reports", "نوع گزارش و تاریخ را انتخاب کنید، بعد چاپ کنید یا ذخیره کنید", "د راپور ډول او نېټه وټاکئ، بیا چاپ یا خوندي یې کړئ", "Choose the report and dates, then print or export");
            A("sub_settings", "زبان، ارز، ظاهر و پشتیبان‌گیری", "ژبه، اسعار، ښکارېدا او پشتیبان نسخه", "Language, currency, appearance and backup");
            A("empty_list", "هنوز چیزی ثبت نشده است.", "تر اوسه څه نه دي ثبت شوي.", "Nothing recorded yet.");
            A("dash_collected", "{0}% فیس دریافت شده است", "{0}% فیس راټول شوی دی", "{0}% of fees collected");
            A("sec_student", "مشخصات شاگرد", "د زده کوونکي مشخصات", "Student details");
            A("sec_course", "کورس و فیس", "کورس او فیس", "Course and fee");
            A("enroll_summary", "خلاصه ثبت نام", "د نوم لیکنې لنډیز", "Enrollment summary");
            A("set_font_status", "فونت: {0}", "فونټ: {0}", "Font: {0}");

            // validation
            A("v_amount", "مبلغ پرداخت باید بزرگتر از صفر باشد.", "د تادیې مقدار باید له صفر څخه ډیر وي.", "The amount must be greater than zero.");
            A("v_course", "کورس را انتخاب کنید.", "کورس وټاکئ.", "Choose a course.");
            A("v_course_name", "نام کورس را وارد کنید.", "د کورس نوم ولیکئ.", "Enter the course name.");
            A("v_date", "تاریخ درست نیست.", "نېټه سمه نه ده.", "The date is not valid.");
            A("v_date_range", "تاریخ شروع باید پیش از تاریخ پایان باشد.", "د پیل نېټه باید د پای له نېټې مخکې وي.", "The start date must be before the end date.");
            A("v_discount", "تخفیف درست نیست و نباید از فیس بیشتر باشد.", "تخفیف سم نه دی او باید له فیس څخه زیات نه وي.", "The discount is not valid and must not be more than the fee.");
            A("v_duration", "مدت باید عددی بین ۰ و ۱۲۰ ماه باشد.", "موده باید د ۰ او ۱۲۰ میاشتو ترمنځ شمېره وي.", "The duration must be a number between 0 and 120 months.");
            A("v_father", "نام پدر را وارد کنید.", "د پلار نوم ولیکئ.", "Enter the father name.");
            A("v_fee", "فیس باید بزرگتر از صفر باشد.", "فیس باید له صفر څخه ډیر وي.", "The fee must be greater than zero.");
            A("v_fix_fields", "لطفاً فیلدهای نشان داده شده را درست کنید.", "مهرباني وکړئ نښه شوي ډګرونه سم کړئ.", "Please correct the marked fields.");
            A("v_name", "نام شاگرد را وارد کنید.", "د زده کوونکي نوم ولیکئ.", "Enter the student name.");
            A("v_paid", "مبلغ پرداخت شده درست نیست و نباید از فیس (بعد از تخفیف) بیشتر باشد.", "تادیه شوې پیسې سمې نه دي او باید له فیس (د تخفیف وروسته) زیاتې نه وي.", "The paid amount is not valid and must not exceed the fee after discount.");
            A("v_phone", "شماره تماس درست نیست.", "د اړیکې شمېره سمه نه ده.", "The phone number is not valid.");
            A("v_rate", "نرخ باید عددی بزرگتر از صفر باشد.", "نرخ باید له صفر څخه ډیره شمېره وي.", "The rate must be a number greater than zero.");
            A("v_student", "شاگرد را انتخاب کنید.", "زده کوونکی وټاکئ.", "Choose a student.");
        }
    }
}
