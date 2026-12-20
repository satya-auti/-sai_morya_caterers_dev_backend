namespace SaiMoryaCaterers.Domain.Enums;

public enum UserRoleType
{
    Customer = 1,
    Manager = 2,
    Employee = 3,
    Admin = 4
}

public enum AccountStatus
{
    Active = 1,
    Inactive = 2,
    Locked = 3,
    Suspended = 4
}

public enum MealType
{
    MorningTea = 1,
    Breakfast = 2,
    Brunch = 3,
    Lunch = 4,
    EveningSnacks = 5,
    Dinner = 6,
    MidnightSnacks = 7
}

public enum FoodType
{
    Vegetarian = 1,
    NonVegetarian = 2,
    Jain = 3,
    Vegan = 4,
    Fasting = 5
}

public enum InquiryStatus
{
    NewInquiry = 1,
    UnderReview = 2,
    QuotationPrepared = 3,
    QuotationSent = 4,
    ConvertedToOrder = 5,
    Rejected = 6,
    Cancelled = 7
}

public enum QuotationStatus
{
    Draft = 1,
    Sent = 2,
    UnderDiscussion = 3,
    Accepted = 4,
    Rejected = 5,
    Expired = 6,
    Revised = 7
}

public enum OrderStatus
{
    NewInquiry = 1,
    UnderReview = 2,
    QuotationPrepared = 3,
    QuotationSent = 4,
    Tentative = 5,
    Confirmed = 6,
    PreparationInProgress = 7,
    ReadyForExecution = 8,
    InProgress = 9,
    Completed = 10,
    Cancelled = 11,
    Rejected = 12
}

public enum PaymentType
{
    BookingAdvance = 1,
    PartialPayment = 2,
    FinalPayment = 3,
    FullPayment = 4,
    Refund = 5
}

public enum PaymentMethodType
{
    Cash = 1,
    UPI = 2,
    Cheque = 3,
    BankTransfer = 4,
    Other = 5
}

public enum OrderPaymentStatus
{
    Unpaid = 1,
    PartiallyPaid = 2,
    FullyPaid = 3,
    Overpaid = 4,
    RefundPending = 5,
    Refunded = 6
}

public enum TransactionStatus
{
    Pending = 1,
    Confirmed = 2,
    Failed = 3,
    Reversed = 4
}

public enum EmployeeType
{
    Permanent = 1,
    Temporary = 2,
    DailyWage = 3,
    Contract = 4,
    PartTime = 5
}

public enum EmployeeSkillCategory
{
    HeadCook = 1,
    Cook = 2,
    AssistantCook = 3,
    Server = 4,
    Cleaner = 5,
    KitchenHelper = 6,
    Driver = 7,
    Supervisor = 8,
    PurchasingStaff = 9,
    Other = 10
}

public enum AssignmentStatus
{
    Assigned = 1,
    Accepted = 2,
    Completed = 3,
    Reassigned = 4,
    Cancelled = 5
}

public enum AttendanceStatus
{
    Scheduled = 1,
    PresentFullDay = 2,
    PresentHalfDay = 3,
    Absent = 4,
    Approved = 5
}

public enum KiranaPurchaseStatus
{
    Pending = 1,
    PartiallyPurchased = 2,
    Purchased = 3,
    Cancelled = 4
}

public enum InventoryTransactionType
{
    StockReceived = 1,
    StockConsumed = 2,
    StockReturned = 3,
    StockAdjustment = 4,
    Wastage = 5
}

public enum ExpenseCategory
{
    Grocery = 1,
    EmployeeWages = 2,
    ManagerExpenses = 3,
    Transportation = 4,
    Fuel = 5,
    EquipmentRental = 6,
    DisposableItems = 7,
    GasAndCookingFuel = 8,
    Water = 9,
    Miscellaneous = 10,
    Other = 11
}

public enum NotificationType
{
    NewCustomerInquiry = 1,
    QuotationSent = 2,
    QuotationAccepted = 3,
    OrderConfirmed = 4,
    OrderModified = 5,
    EmployeeAssigned = 6,
    UpcomingFunction = 7,
    AdvancePaymentReceived = 8,
    PaymentPending = 9,
    EmployeePaymentCompleted = 10,
    KiranaListGenerated = 11,
    OrderCompleted = 12,
    OrderCancelled = 13
}

public enum IngredientCategory
{
    Rice = 1,
    WheatAndFlour = 2,
    Pulses = 3,
    Vegetables = 4,
    Fruits = 5,
    Spices = 6,
    CookingOil = 7,
    DairyProducts = 8,
    SugarAndSweets = 9,
    DryFruits = 10,
    Beverages = 11,
    DisposableItems = 12,
    CleaningMaterials = 13,
    Other = 14
}

public enum MeasurementUnitType
{
    Kilogram = 1,
    Gram = 2,
    Liter = 3,
    Milliliter = 4,
    Piece = 5,
    Packet = 6,
    Box = 7,
    Bag = 8,
    Bottle = 9,
    Dozen = 10
}
