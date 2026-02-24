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
            CTImageViewModel = new CTImageViewModel(plan.StructureSet.Image);
            PatientShiftViewModel = new PatientShiftViewModel(plan);
            FieldViewModel = new FieldViewModel(plan);
        }

        public PatientViewModel PatientViewModel { get; }
        public PlanViewModel PlanViewModel { get; }
        public CTImageViewModel CTImageViewModel { get; }
        public PatientShiftViewModel PatientShiftViewModel { get; }
        public FieldViewModel FieldViewModel { get; }
    }
}
