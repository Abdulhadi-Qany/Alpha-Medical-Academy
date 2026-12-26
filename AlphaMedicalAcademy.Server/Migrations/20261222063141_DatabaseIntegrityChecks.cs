using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AlphaMedicalAcademy.Server.Migrations
{
    /// <inheritdoc />
    public partial class DatabaseIntegrityChecks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF EXISTS (
    SELECT 1 FROM dbo.PaymentRefunds
    WHERE Amount < 0 OR Amount > 99999999.99
) THROW 50001, 'Database integrity migration blocked: PaymentRefunds contains an amount outside decimal(10,2) or negative.', 1;

IF EXISTS (
    SELECT 1 FROM dbo.Courses
    WHERE LearningHours < 0 OR LearningHours > 99999999.99
) THROW 50002, 'Database integrity migration blocked: Courses contains LearningHours outside decimal(10,2).', 1;

IF EXISTS (
    SELECT 1 FROM dbo.CourseGradingConfigs
    WHERE LatePenaltyPercent < 0 OR LatePenaltyPercent > 100
) THROW 50003, 'Database integrity migration blocked: CourseGradingConfigs contains an invalid LatePenaltyPercent.', 1;
");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                table: "PaymentRefunds",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "LearningHours",
                table: "Courses",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AlterColumn<decimal>(
                name: "LatePenaltyPercent",
                table: "CourseGradingConfigs",
                type: "decimal(5,2)",
                precision: 5,
                scale: 2,
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(18,2)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Subscription_Period_Valid",
                table: "Subscriptions",
                sql: "[CurrentPeriodEndUtc] >= [CurrentPeriodStartUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Subscription_Price_NonNegative",
                table: "Subscriptions",
                sql: "[Price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SubscriptionInvoice_Amount_NonNegative",
                table: "SubscriptionInvoices",
                sql: "[Amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_SubscriptionInvoice_Period_Valid",
                table: "SubscriptionInvoices",
                sql: "[BillingPeriodEndUtc] >= [BillingPeriodStartUtc]");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentCourseGrade_Adjustment_Range",
                table: "StudentCourseGrades",
                sql: "[ManualAdjustmentPercent] >= -100 AND [ManualAdjustmentPercent] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentCourseGrade_FinalPercentage_Range",
                table: "StudentCourseGrades",
                sql: "[FinalPercentage] >= 0 AND [FinalPercentage] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_StudentCourseGrade_Gpa_Range",
                table: "StudentCourseGrades",
                sql: "[GpaPoints] IS NULL OR ([GpaPoints] >= 0 AND [GpaPoints] <= 4)");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransaction_Amount_NonNegative",
                table: "PaymentTransactions",
                sql: "[Amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentTransaction_Refunded_NonNegative",
                table: "PaymentTransactions",
                sql: "[RefundedAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentRefund_Amount_NonNegative",
                table: "PaymentRefunds",
                sql: "[Amount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentOrder_Discount_NonNegative",
                table: "PaymentOrders",
                sql: "[DiscountAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentOrder_Subtotal_NonNegative",
                table: "PaymentOrders",
                sql: "[SubtotalAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentOrder_Tax_NonNegative",
                table: "PaymentOrders",
                sql: "[TaxAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_PaymentOrder_Total_NonNegative",
                table: "PaymentOrders",
                sql: "[TotalAmount] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ManualAssessmentScore_ObtainedMarks_NonNegative",
                table: "ManualAssessmentScores",
                sql: "[ObtainedMarks] IS NULL OR [ObtainedMarks] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ManualAssessment_MaxMarks_NonNegative",
                table: "ManualAssessments",
                sql: "[MaxMarks] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonProgress_Position_NonNegative",
                table: "LessonProgress",
                sql: "[LastPositionSeconds] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_LessonProgress_WatchedPercent_Range",
                table: "LessonProgress",
                sql: "[WatchedPercent] >= 0 AND [WatchedPercent] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_GradeCategory_Weight_Range",
                table: "GradeCategories",
                sql: "[Weight] >= 0 AND [Weight] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Enrollment_AmountPaid_NonNegative",
                table: "Enrollments",
                sql: "[AmountPaid] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Course_DiscountPrice_NonNegative",
                table: "Courses",
                sql: "[DiscountPrice] IS NULL OR [DiscountPrice] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Course_LearningHours_NonNegative",
                table: "Courses",
                sql: "[LearningHours] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_Course_Price_NonNegative",
                table: "Courses",
                sql: "[Price] >= 0");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseGradingConfig_LatePenalty_Range",
                table: "CourseGradingConfigs",
                sql: "[LatePenaltyPercent] >= 0 AND [LatePenaltyPercent] <= 100");

            migrationBuilder.AddCheckConstraint(
                name: "CK_CourseGradingConfig_PassingScore_Range",
                table: "CourseGradingConfigs",
                sql: "[PassingScorePercent] >= 0 AND [PassingScorePercent] <= 100");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_Subscription_Period_Valid",
                table: "Subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Subscription_Price_NonNegative",
                table: "Subscriptions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SubscriptionInvoice_Amount_NonNegative",
                table: "SubscriptionInvoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_SubscriptionInvoice_Period_Valid",
                table: "SubscriptionInvoices");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentCourseGrade_Adjustment_Range",
                table: "StudentCourseGrades");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentCourseGrade_FinalPercentage_Range",
                table: "StudentCourseGrades");

            migrationBuilder.DropCheckConstraint(
                name: "CK_StudentCourseGrade_Gpa_Range",
                table: "StudentCourseGrades");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransaction_Amount_NonNegative",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentTransaction_Refunded_NonNegative",
                table: "PaymentTransactions");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentRefund_Amount_NonNegative",
                table: "PaymentRefunds");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentOrder_Discount_NonNegative",
                table: "PaymentOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentOrder_Subtotal_NonNegative",
                table: "PaymentOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentOrder_Tax_NonNegative",
                table: "PaymentOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_PaymentOrder_Total_NonNegative",
                table: "PaymentOrders");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ManualAssessmentScore_ObtainedMarks_NonNegative",
                table: "ManualAssessmentScores");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ManualAssessment_MaxMarks_NonNegative",
                table: "ManualAssessments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonProgress_Position_NonNegative",
                table: "LessonProgress");

            migrationBuilder.DropCheckConstraint(
                name: "CK_LessonProgress_WatchedPercent_Range",
                table: "LessonProgress");

            migrationBuilder.DropCheckConstraint(
                name: "CK_GradeCategory_Weight_Range",
                table: "GradeCategories");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Enrollment_AmountPaid_NonNegative",
                table: "Enrollments");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Course_DiscountPrice_NonNegative",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Course_LearningHours_NonNegative",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_Course_Price_NonNegative",
                table: "Courses");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseGradingConfig_LatePenalty_Range",
                table: "CourseGradingConfigs");

            migrationBuilder.DropCheckConstraint(
                name: "CK_CourseGradingConfig_PassingScore_Range",
                table: "CourseGradingConfigs");

            migrationBuilder.AlterColumn<decimal>(
                name: "Amount",
                table: "PaymentRefunds",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "LearningHours",
                table: "Courses",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(10,2)",
                oldPrecision: 10,
                oldScale: 2);

            migrationBuilder.AlterColumn<decimal>(
                name: "LatePenaltyPercent",
                table: "CourseGradingConfigs",
                type: "decimal(18,2)",
                nullable: false,
                oldClrType: typeof(decimal),
                oldType: "decimal(5,2)",
                oldPrecision: 5,
                oldScale: 2);
        }
    }
}
