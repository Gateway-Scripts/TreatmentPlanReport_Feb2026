using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using VMS.TPS.Common.Model.API;
using VMS.TPS.Common.Model.Types;

namespace TreatmentPlanReport.Models
{
    public class FieldModel
    {
        //Field Properties
        public string FieldID { get; set; }
        public string FieldName { get; set; }
        public string MachineID { get; set; }
        public string MachineType { get; set; }
        public string Technique { get; set; }
        public string MLCType { get; set; }
        public string EnergyMode { get; set; }
        public double DoseRate { get; set; }

        //Geometric Properties
        public string Gantry { get; set; }
        public double Collimator { get; set; }
        public double Couch { get; set; }
        public double X1 { get; set; }
        public double X2 { get; set; }
        public double FieldX { get; set; }
        public double Y1 { get; set; }
        public double Y2 { get; set; }
        public double FieldY { get; set; }
        public string Isocenter { get; set; }
        public double SSD { get; set; }
        public double MU { get; set; }
        //DRR Image
        public BitmapSource DRR { get; set; }
        public FieldModel(Beam beam, PlanSetup plan)
        {
            FieldID = beam.Id;
            FieldName = beam.Name;
            MachineID = beam.TreatmentUnit.Id;
            MachineType = beam.TreatmentUnit.MachineModelName;
            Technique = beam.Technique.Id;
            MLCType = beam.MLCPlanType.ToString();
            EnergyMode = beam.EnergyModeDisplayName;
            DoseRate = beam.DoseRate;
            Gantry = GetGantry(beam);
            Collimator = beam.ControlPoints.First().CollimatorAngle;
            Couch = beam.ControlPoints.First().PatientSupportAngle;
            X1 = beam.ControlPoints.Min(cp => cp.JawPositions.X1) / 10.0;
            X2 = beam.ControlPoints.Max(cp => cp.JawPositions.X2) / 10.0;
            FieldX = X2 - X1;
            Y1 = beam.ControlPoints.Min(cp => cp.JawPositions.Y1) / 10.0;
            Y2 = beam.ControlPoints.Max(cp => cp.JawPositions.Y2) / 10.0;
            FieldY = Y2 - Y1;
            Isocenter = GetIsocenter(beam, plan);
            SSD = beam.Meterset.Value;
            MU = beam.Meterset.Value;
            DRR = BuildDRR(beam, plan);
        }

        public unsafe BitmapSource BuildDRR(Beam beam, PlanSetup plan)
        {
            if (beam.ReferenceImage == null) { return null; }
            var drr = beam.ReferenceImage;
            int[,] pixels = new int[drr.YSize, drr.XSize];
            drr.GetVoxels(0, pixels);

            // Find min/max for normalization
            int drr_min = 0;
            int drr_max = 30000;
            //for (int y = 0; y < drr.YSize; y++)
            //{
            //    for (int x = 0; x < drr.XSize; x++)
            //    {
            //        int val = pixels[y, x];
            //        if (val < drr_min) drr_min = val;
            //        if (val > drr_max) drr_max = val;
            //    }
            //}

            // Create BGR32 image using unsafe pointer for speed
            PixelFormat format = PixelFormats.Bgr32;
            int stride = drr.XSize * 4; // 4 bytes per pixel
            byte[] image_bytes = new byte[stride * drr.YSize];

            fixed (byte* ptr = image_bytes)
            {
                int* intPtr = (int*)ptr;
                double range = drr_max - drr_min;

                // Convert grayscale to BGR32 format
                for (int y = 0; y < drr.YSize; y++)
                {
                    for (int x = 0; x < drr.XSize; x++)
                    {
                        double value = pixels[x, y];
                        byte grayValue = (byte)(255 * ((value - drr_min) / range));

                        // BGR32: B, G, R, A (little-endian)
                        int index = y * drr.XSize + x;
                        intPtr[index] = (grayValue << 16) | (grayValue << 8) | grayValue;
                    }
                }

                // Draw target contour
                DrawTargetContour(intPtr, drr, beam, plan);

                // Draw graticule
                DrawGraticule(intPtr, drr);
            }

            return BitmapSource.Create(drr.XSize, drr.YSize, 25.4 / drr.XRes, 25.4 / drr.YRes,
                format, null, image_bytes, stride);
        }

        private unsafe void DrawTargetContour(int* imagePtr, Image drr, Beam beam, PlanSetup plan)
        {
            if (string.IsNullOrEmpty(plan.TargetVolumeID)) return;

            var targetStructure = plan.StructureSet.Structures.FirstOrDefault(s => s.Id == plan.TargetVolumeID);
            if (targetStructure == null) return;

            // Convert structure color to BGR32 format
            var structColor = targetStructure.Color;
            int color = (structColor.R << 16) | (structColor.G << 8) | structColor.B;

            var bevContour = beam.GetStructureOutlines(targetStructure, false); // Get contour in BEV
            if (bevContour != null && bevContour.Length > 0)
            {
                try
                {
                    foreach (var contour in bevContour)
                    {
                        DrawContourPoints(imagePtr, drr, contour, color);
                    }
                }
                catch { }
            }
        }

        private unsafe void DrawContourPoints(int* imagePtr, Image drr, System.Windows.Point[] points, int color)
        {
            if (points == null || points.Length < 2) return;

            // Center of image in mm
            double centerX = drr.XSize * drr.XRes / 2.0;
            double centerY = drr.YSize * drr.YRes / 2.0;

            for (int i = 0; i < points.Length; i++)
            {
                var p1 = points[i];
                var p2 = points[(i + 1) % points.Length];

                // Convert from mm to pixel coordinates
                int x1 = (int)((p1.X / drr.XRes) + drr.XSize / 2.0);
                int y1 = (int)((p1.Y / drr.YRes) + drr.YSize / 2.0);
                int x2 = (int)((p2.X / drr.XRes) + drr.XSize / 2.0);
                int y2 = (int)((p2.Y / drr.YRes) + drr.YSize / 2.0);

                DrawLine(imagePtr, drr.XSize, drr.YSize, x1, y1, x2, y2, color);
            }
        }

        private unsafe void DrawGraticule(int* imagePtr, Image drr)
        {
            // Golden color (255, 215, 0) in BGR format
            uint goldColor = 0xFF00D7FF;

            int centerX = drr.XSize / 2;
            int centerY = drr.YSize / 2;

            // Draw horizontal and vertical center lines
            for (int x = 0; x < drr.XSize; x++)
            {
                SetPixel(imagePtr, drr.XSize, drr.YSize, x, centerY, (int)goldColor);
            }
            for (int y = 0; y < drr.YSize; y++)
            {
                SetPixel(imagePtr, drr.XSize, drr.YSize, centerX, y, (int)goldColor);
            }

            // Draw tick marks every cm (10 mm) and wider every 5 cm (50 mm)
            double mmPerPixel = drr.XRes;
            int pixelsPerCm = (int)(10.0 / mmPerPixel);
            int pixelsPer5Cm = (int)(50.0 / mmPerPixel);

            // Horizontal tick marks
            for (int tick = -200; tick <= 200; tick++)
            {
                int xPos = centerX + tick * pixelsPerCm;
                if (xPos < 0 || xPos >= drr.XSize) continue;

                bool isWide = (tick % 5) == 0;
                int tickLength = isWide ? 10 : 5;

                for (int i = -tickLength; i <= tickLength; i++)
                {
                    SetPixel(imagePtr, drr.XSize, drr.YSize, xPos, centerY + i, (int)goldColor);
                }
            }

            // Vertical tick marks
            for (int tick = -200; tick <= 200; tick++)
            {
                int yPos = centerY + tick * pixelsPerCm;
                if (yPos < 0 || yPos >= drr.YSize) continue;

                bool isWide = (tick % 5) == 0;
                int tickLength = isWide ? 10 : 5;

                for (int i = -tickLength; i <= tickLength; i++)
                {
                    SetPixel(imagePtr, drr.XSize, drr.YSize, centerX + i, yPos, (int)goldColor);
                }
            }
        }

        private unsafe void SetPixel(int* imagePtr, int width, int height, int x, int y, int color)
        {
            if (x >= 0 && x < width && y >= 0 && y < height)
            {
                imagePtr[y * width + x] = (int)color;
            }
        }

        private unsafe void DrawLine(int* imagePtr, int width, int height, int x0, int y0, int x1, int y1, int color)
        {
            // Bresenham's line algorithm
            int dx = Math.Abs(x1 - x0);
            int dy = Math.Abs(y1 - y0);
            int sx = x0 < x1 ? 1 : -1;
            int sy = y0 < y1 ? 1 : -1;
            int err = dx - dy;

            while (true)
            {
                SetPixel(imagePtr, width, height, x0, y0, color);

                if (x0 == x1 && y0 == y1) break;

                int e2 = 2 * err;
                if (e2 > -dy)
                {
                    err -= dy;
                    x0 += sx;
                }
                if (e2 < dx)
                {
                    err += dx;
                    y0 += sy;
                }
            }
        }

        private string GetIsocenter(Beam beam, PlanSetup plan)
        {
            var isocenter = beam.IsocenterPosition;
            var userIso = plan.StructureSet.Image.DicomToUser(isocenter, plan);
            return $"({userIso.x / 10.0:F1}, {userIso.y / 10.0:F1}, {userIso.z / 10.0:F1})";
        }

        private string GetGantry(Beam beam)
        {
            if (beam.Technique.Id.Contains("ARC"))
            {
                return $"{beam.ControlPoints.First().GantryAngle}" +
                    $" {(beam.GantryDirection == GantryDirection.Clockwise ? "CW" : "CCW")} " +
                    $"{beam.ControlPoints.Last().GantryAngle}";
            }
            return beam.ControlPoints.First().GantryAngle.ToString();
        }
    }
}
