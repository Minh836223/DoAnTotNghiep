using System.ComponentModel.DataAnnotations;

namespace SmartTutor.ViewModels
{
    public class IncomeDetailViewModel
    {
        public string CourseName { get; set; } = "";
        public string? Thumbnail { get; set; }
        public int TotalOrders { get; set; }
        public decimal CourseRevenue { get; set; }
        public decimal CommissionRate { get; set; }
        public decimal Earnings { get; set; }
    }

    public class LoginViewModel
    {
        [Required(ErrorMessage = "Vui lÃ²ng nháº­p Email.")]
        [EmailAddress(ErrorMessage = "Email khÃ´ng Ä‘Ãºng Ä‘á»‹nh dáº¡ng.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Vui lÃ²ng nháº­p máº­t kháº©u.")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = null!;

        public bool RememberMe { get; set; }
    }

    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Vui lÃ²ng nháº­p há» tÃªn.")]
        [MaxLength(100)]
        public string FullName { get; set; } = null!;

        [Required(ErrorMessage = "Vui lÃ²ng nháº­p email.")]
        [EmailAddress(ErrorMessage = "Email khÃ´ng Ä‘Ãºng Ä‘á»‹nh dáº¡ng.")]
        public string Email { get; set; } = null!;

        [Required(ErrorMessage = "Vui lÃ²ng nháº­p máº­t kháº©u.")]
        [DataType(DataType.Password)]
        [MinLength(6, ErrorMessage = "Máº­t kháº©u pháº£i tá»« 6 kÃ½ tá»± trá»Ÿ lÃªn.")]
        public string Password { get; set; } = null!;

        [Required(ErrorMessage = "Vui lÃ²ng xÃ¡c nháº­n máº­t kháº©u.")]
        [DataType(DataType.Password)]
        [Compare("Password", ErrorMessage = "Máº­t kháº©u xÃ¡c nháº­n khÃ´ng khá»›p.")]
        public string ConfirmPassword { get; set; } = null!;

        [Required(ErrorMessage = "Vui lÃ²ng nháº­p sá»‘ Ä‘iá»‡n thoáº¡i.")]
        [MaxLength(20)]
        [RegularExpression(@"^0\d{9,10}$", ErrorMessage = "Sá»‘ Ä‘iá»‡n thoáº¡i khÃ´ng há»£p lá»‡ (pháº£i báº¯t Ä‘áº§u báº±ng 0 vÃ  cÃ³ 10-11 chá»¯ sá»‘).")]
        public string? Phone { get; set; }

        [Range(10, 100, ErrorMessage = "Äá»™ tuá»•i pháº£i tá»« 10 Ä‘áº¿n 100.")]
        public int? Age { get; set; }

        [MaxLength(100)]
        public string? Occupation { get; set; }
    }
}
