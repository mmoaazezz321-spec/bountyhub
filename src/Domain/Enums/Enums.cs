namespace Domain.Enums;
public enum UserRole { User, Admin }
public enum ProblemCategory { Software, AI, UIUX, Engineering, Business }
public enum Currency { EGP, USD }
public enum ProblemStatus { Open, Reviewing, Completed, ExpiredSplit }
public enum SubmissionStatus { Pending, Shortlisted, Winner, Rejected }
public enum ProjectStatus { PendingQC, Approved, Rejected, SoldExclusive }
public enum LicenseType { Standard, Exclusive }
public enum OrderStatus { Completed, Disputed, Refunded }
public enum DisputeStatus { Open, ResolvedBuyer, ResolvedSeller }
public enum TransactionType { EscrowLock, BountyPayout, ProjectSale, CommissionFee, Withdrawal, Deposit, Refund }
public enum PaymentMethod { VodafoneCash, InstaPay, Card, PayPal }
public enum TransactionStatus { Pending, Completed, Failed }
