using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;

namespace TreatmentPlanReport.ViewModels
{
    public class PatientViewModel
    {
        //prop + TAB => type the object type + TAB + TAB => Type in the variable name + ENTER
        public string PatientId { get; set; }
        public string PatientFirstName { get; set; }
        public string PatientLastName { get; set; }
        public string DateOfBirth { get; set; }
        public string Hospital { get; set; }
        public string Department { get; set; }
        //ctor + TAB
        //constructor requires patient object as input
        public PatientViewModel(Patient patient)
        {
            PatientId = patient.Id;
            PatientFirstName = patient.FirstName;
            PatientLastName = patient.LastName;
            //check the date of birth is not null then convert to string.
            //ternary operator: condition? return if true: return if false.
            DateOfBirth = patient.DateOfBirth == null ? "No DOB" : patient.DateOfBirth.Value.ToShortDateString();
            Hospital = patient.Hospital.Id;
            Department = patient.DefaultDepartment.Id;
        }
    }
}
