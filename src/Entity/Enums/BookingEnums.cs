namespace Idtp.Entity.Enums;

public enum BookingServiceKind
{
    Accommodation = 0,
    TourPackage = 1,
    TourGuide = 2
}

public enum BookingStatus
{
    Pending = 0,
    Confirmed = 1,
    Declined = 2,
    Withdrawn = 3,
    Expired = 4,
    ReleasedByOperator = 5
}

public enum EnquiryStatus
{
    Open = 0,
    Answered = 1,
    Closed = 2
}

public enum NotificationType
{
    BookingRequested = 0,
    BookingConfirmed = 1,
    BookingDeclined = 2,
    BookingExpired = 3,
    BookingWithdrawn = 4,
    BookingReleased = 5,
    EnquiryReceived = 6,
    EnquiryAnswered = 7,
    SystemNotice = 8
}
