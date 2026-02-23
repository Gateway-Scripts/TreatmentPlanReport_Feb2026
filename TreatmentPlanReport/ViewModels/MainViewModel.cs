using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using VMS.TPS.Common.Model.API;

namespace TreatmentPlanReport.ViewModels
{
    public class MainViewModel
    {
        public MainViewModel(Patient patient, PlanSetup plan)
        {
            PatientViewModel = new PatientViewModel(patient);
            PlanViewModel = new PlanViewModel(plan);
        }

        public PatientViewModel PatientViewModel { get; }
        public PlanViewModel PlanViewModel { get; }
    }
}
