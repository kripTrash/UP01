using System;

namespace wpfapp
{
    public class ServiceRequestView
    {
        public int ServiceRequestId { get; set; }
        public string Address { get; set; }
        public string ApplicantName { get; set; }
        public string ContactPhone { get; set; }
        public string ProblemDescription { get; set; }
        public string EmployeeName { get; set; }
        public string StatusName { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    public class AddressView
    {
        public string FullAddress { get; set; }
    }

    public class EmployeeView
    {
        public string FullName { get; set; }
        public string Phone { get; set; }
        public string Position { get; set; }
        public string ActiveLabel { get; set; }
    }

    public class PartnerView
    {
        public string FullName { get; set; }
        public string Phone { get; set; }
    }

    public class ApartmentOption
    {
        public int ApartmentId { get; set; }
        public string DisplayName { get; set; }
    }

    public class EmployeeOption
    {
        public int? EmployeeId { get; set; }
        public string DisplayName { get; set; }
    }

    public class StatusOption
    {
        public int RequestStatusId { get; set; }
        public string Name { get; set; }
    }

    public class AddressOption
    {
        public int? AddressId { get; set; }
        public string DisplayName { get; set; }
    }

    public class HistoryView
    {
        public DateTime ChangedAt { get; set; }
        public string StatusName { get; set; }
        public string EmployeeName { get; set; }
        public string Address { get; set; }
        public string ApplicantName { get; set; }
        public string ProblemDescription { get; set; }
        public string Comment { get; set; }
    }
}
