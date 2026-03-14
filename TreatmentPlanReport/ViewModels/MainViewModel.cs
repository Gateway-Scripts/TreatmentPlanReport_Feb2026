using Microsoft.Win32;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Documents;
using System.Windows.Media.Imaging;
using TreatmentPlanReport.Helpers;
using TreatmentPlanReport.Services;
using TreatmentPlanReport.Views;
using VMS.TPS.Common.Model.API;

namespace TreatmentPlanReport.ViewModels
{
    public class MainViewModel
    {
        public RelayCommand OnPrint { get; set; }
        public RelayCommand OnPost { get; set; }
        public MainViewModel(Patient patient, PlanSetup plan, string userId)
        {
            _userId = userId;
            PatientViewModel = new PatientViewModel(patient);
            PlanViewModel = new PlanViewModel(plan);
            CTImageViewModel = new CTImageViewModel(plan.StructureSet.Image);
            PatientShiftViewModel = new PatientShiftViewModel(plan);
            FieldViewModel = new FieldViewModel(plan);
            OnPrint = new RelayCommand(Print);
            OnPost = new RelayCommand(Post);
        }

        private void Print(object obj)
        {
            FlowDocument fd = new FlowDocument { FontSize = 12, FontFamily = new System.Windows.Media.FontFamily("Franklin Gothic") };
            fd.Blocks.Add(new Paragraph(new Run("Treatment Plan Report")));
            fd.Blocks.Add(new BlockUIContainer(new PatientView { DataContext = PatientViewModel }));
            fd.Blocks.Add(new BlockUIContainer(new PlanView { DataContext = PlanViewModel }));
            foreach (var field in FieldViewModel.Fields)
            {
                fd.Blocks.Add(new BlockUIContainer(new FieldDetailsView { DataContext = field }));
            }
            
            System.Windows.Controls.PrintDialog printer = new System.Windows.Controls.PrintDialog();
            //printer.PrintTicket.PageOrientation = System.Printing.PageOrientation.Landscape;
            fd.PageHeight = 1056;
            fd.PageWidth = 816;
            fd.PagePadding = new System.Windows.Thickness(50);
            fd.ColumnGap = 0;
            fd.ColumnWidth = 816;
            IDocumentPaginatorSource source = fd;
            if (printer.ShowDialog() == true)
            {
                printer.PrintDocument(source.DocumentPaginator, "TreatmentPlanReport");
            }
        }

        private void Post(object obj)
        {
            //go get the document.
            OpenFileDialog ofd = new OpenFileDialog();
            ofd.Filter = "PDF Document (*.pdf)|*.pdf";
            ofd.Title = "Select Document to upload";
            if(ofd.ShowDialog() == true)
            {
                //upload file.
                DocumentInsertService.InsertDocument(_userId.Split('\\').Last(),ofd.FileName,"Treatment Plan Report");
            }
        }

        private string _userId;

        public PatientViewModel PatientViewModel { get; }
        public PlanViewModel PlanViewModel { get; }
        public CTImageViewModel CTImageViewModel { get; }
        public PatientShiftViewModel PatientShiftViewModel { get; }
        public FieldViewModel FieldViewModel { get; }
    }
}
