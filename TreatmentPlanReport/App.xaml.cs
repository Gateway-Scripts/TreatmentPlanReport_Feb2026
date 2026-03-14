using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using TreatmentPlanReport.ViewModels;
using TreatmentPlanReport.Views;
using vms = VMS.TPS.Common.Model.API;

namespace TreatmentPlanReport
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : Application
    {
        private string _patientId;
        private string _courseId;
        private string _planId;

        //Method that runs when the application starts.
        private void Application_Startup(object sender, StartupEventArgs e)
        {
            //connect to Eclipse
            //Application class exists in both System.Windows and VMS.TPS.Common.Model.API.
            //generate a using directive to point to VMS libraries to remove ambiguity.
        
            //add a using block to dispose the eclipse application when the app is closed.
            using (var app = vms.Application.CreateApplication())
            {
                //string interpolation ($)
                //$"Text shown here {C# variable}";
                //MessageBox.Show($"user {app.CurrentUser.Id} connected to Eclipse.");
                //a few hardcoded variables to be replaced later.
                _patientId = "RapidPlan-01";
                _courseId = "Demo";
                _planId = "IMRT Calc";
                vms.Patient patient = app.OpenPatientById(_patientId);
                //a couple of linq expressions to find the plan. 
                //LINQ = Language Integrated Query. 
                //A collection.LinqExpression(placeholder=>placeholder[Condition]);
                vms.Course course = patient.Courses.FirstOrDefault(c => c.Id == _courseId);
                vms.PlanSetup plan = course.PlanSetups.FirstOrDefault(p => p.Id == _planId);
                //PatientView pv = new PatientView();
                //Set the datacontext so the patient View knows where to evaluate the binding expressions.
                //pv.DataContext = new PatientViewModel(patient);
                //Crate my MainView and set the content to the patient view.
                var mainView = new MainView();
                mainView.DataContext = new MainViewModel(patient, plan, app.CurrentUser.Id);
                //mainView.Content = pv;
                //open the window
                mainView.ShowDialog();
            }
        }
    }
}
