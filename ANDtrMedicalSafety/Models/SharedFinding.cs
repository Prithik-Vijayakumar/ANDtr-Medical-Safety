namespace ANDtrMedicalSafety.Models
{
    public class SharedFinding
    {
        public int ShareID { get; set; }

        public int FindingID { get; set; }

        public int CustomerID { get; set; }

        public DateTime SharedDate { get; set; }
    }
}