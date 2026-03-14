using DocInsertTest.FhirModels;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;

namespace TreatmentPlanReport.Services
{
    public static class DocumentInsertService
    {
        //Configure ARIA API URLs
        private static string tokenUrl = "https://master-ae.vic.com:44333/tokenservice/connect/token";
        private static string baseUrl = "https://master-ae:55370/fhir/r4";
        //TODO Replace here with your own client id and secret
        //===================================
        private static string clientId = "1d36584e-1ea2-45c4-bede-ea690fcaeafa";
        private static string clientSecret = "GatewayScripts_Varian!2026";
        private static string scopes = "system/ActivityDefinition.rs system/AllergyIntolerance.cruds system/AllergyIntolerance.rs system/Appointment.cruds system/Appointment.rs system/AuditEvent.c system/AuditEvent.cruds system/BodyStructure.rs system/CarePlan.rs system/CareTeam.cruds system/CareTeam.rs system/ChargeItem.cruds system/ChargeItem.rs system/Condition.cruds system/Condition.rs system/Device.rs system/DocumentReference.cruds system/DocumentReference.rs system/Group.rs system/HealthcareService.rs system/Location.rs system/Observation.rs system/Organization.rs system/Patient.cruds system/Patient.rs system/Practitioner.cruds system/Practitioner.rs system/Procedure.rs system/ServiceRequest.rs system/Task.cruds system/Task.rs system/ValueSet.rs user/ActivityDefinition.rs user/AllergyIntolerance.cruds user/AllergyIntolerance.rs user/Appointment.cruds user/Appointment.rs user/AuditEvent.c user/AuditEvent.cruds user/BodyStructure.rs user/CarePlan.rs user/CareTeam.cruds user/CareTeam.rs user/ChargeItem.cruds user/ChargeItem.rs user/Condition.cruds user/Condition.rs user/Device.rs user/DocumentReference.cruds user/DocumentReference.rs user/Group.rs user/HealthcareService.rs user/Location.rs user/Observation.rs user/Organization.rs user/Patient.cruds user/Patient.rs user/Practitioner.cruds user/Practitioner.rs user/Procedure.rs user/ServiceRequest.rs user/Task.cruds user/Task.rs user/ValueSet.rs";

        public static void InsertDocument(string userId, string filename, string docType)
        {
            var handler = new HttpClientHandler
            {
                ServerCertificateCustomValidationCallback = (message, cert, chain, errors) => true
            };
            using (var client = new HttpClient(handler))
            {
                Dictionary<string, string> credentials = new Dictionary<string, string>();
                credentials.Add("grant_type", "client_credentials");
                credentials.Add("client_id", clientId);
                credentials.Add("client_secret", clientSecret);
                credentials.Add("scope", scopes);

                Console.WriteLine("Requesting bearer token");
                var response = client.PostAsync(tokenUrl, new FormUrlEncodedContent(credentials));
                var result = response.Result.Content.ReadAsStringAsync();
                var tokenJson = JObject.Parse(result.Result);
                var token = tokenJson["access_token"].ToString();
                Console.WriteLine($"Bearer token acquired: {token}");
                //now that we have the bearer token, this is the authentication mechanism.
                //set the authorization of the client.
                client.DefaultRequestHeaders.Add("Authorization", $"Bearer {token}");
                client.DefaultRequestHeaders.Add("Accept", "application/fhir+json");

                string patientId = "RapidPlan-01";
                Console.WriteLine($"Requesting patient from ID: {patientId}");
                //GET http://master-ae:55370/fhir/r4/Patient?identifier=RapidPlan-01&_pretty=true;
                string profile = "Patient";
                var search = new Dictionary<string, string> { { "identifier", patientId } };
                string patientFhirId = GetIdFromSearch(baseUrl, client, profile, search);

                string orgProfile = "Organization";
                var orgSearch = new Dictionary<string, string>
                {
                    {"name","prototype" },
                    {"type","prov" }
                };
                string orgFhirId = GetIdFromSearch(baseUrl, client, orgProfile, orgSearch);
                string practProfile = "Practitioner";
                var practSearch = new Dictionary<string, string>
                {
                    { "identifier",userId }
                };
                string practId = GetIdFromSearch(baseUrl, client, practProfile, practSearch);
                // Get valid document types from ARIA
                Console.WriteLine("\nFetching valid document types...");
                var validDocTypes = GetValidDocumentTypes(baseUrl, client, orgFhirId);
                Console.WriteLine($"Found {validDocTypes.Count} valid document types:");
                foreach (var type in validDocTypes)
                {
                    Console.WriteLine($"  - {type}");
                }
                //TODO Replace here your own document 
                //===================================
                //string filePath = @"C:\Users\mschmidt\Documents\testreport1.pdf";
                //string docType = "Treatment Plan Report";
                string docCode = validDocTypes.FirstOrDefault(v => v.Value == docType).Key ?? "1"; // Use first valid type or fallback
                string docCategory = "Patient Document"; // Document class - e.g., "Patient Document", "Progress Note", "PDF", etc.

                Console.WriteLine($"\nUsing document type: {docType}");
                var docRef = CreateDocumentReference(patientFhirId, filename, docCode, docType, docCategory, orgFhirId,  userId, practId);

                PostDocumentReference(baseUrl, client, docRef);

            }
        }
        private static string GetIdFromSearch(string baseUrl, HttpClient client, string profile, Dictionary<string, string> search)
        {
            string searchParams = String.Join("&", search.Select(kvp => $"{kvp.Key}={kvp.Value}"));
            string patientUrl = $"{baseUrl}/{profile}?{searchParams}&_pretty=true";
            var patientResponse = client.GetAsync(patientUrl);
            var patientResult = patientResponse.Result.Content.ReadAsStringAsync().Result;
            Console.WriteLine($"{profile} Idenfitied: {patientResult}");
            return JObject.Parse(patientResult)["entry"][0]["resource"]["id"].ToString();
        }

        private static Dictionary<string, string> GetValidDocumentTypes(string baseUrl, HttpClient client, string publisher)
        {
            var documentTypes = new Dictionary<string, string>();
            try
            {
                string valueSetUrl = $"{baseUrl}/ValueSet/$expand?url=http://varian.com/fhir/ValueSet/documentreference-type&publisher={publisher}";
                Console.WriteLine($"Querying: {valueSetUrl}");
                var response = client.GetAsync(valueSetUrl);
                var result = response.Result.Content.ReadAsStringAsync().Result;

                if (response.Result.IsSuccessStatusCode)
                {

                    var valueSetJson = JObject.Parse(result);
                    foreach (var entry in valueSetJson["entry"])
                    {
                        var expansion = entry["resource"]["expansion"];
                        if (expansion != null && expansion["contains"] != null)
                        {
                            foreach (var item in expansion["contains"])
                            {
                                documentTypes.Add(item["code"]?.ToString(), item["display"]?.ToString());
                            }
                        }
                    }
                }
                else
                {
                    Console.WriteLine($"Warning: Could not fetch document types. Status: {response.Result.StatusCode}");
                    Console.WriteLine($"Response: {result}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Warning: Error fetching document types: {ex.Message}");
            }

            return documentTypes;
        }


        private static DocumentReference CreateDocumentReference(string patientFhirId, string filePath, string docCode, string documentType, string documentCategory, string documentLocation, string userId,string practId)
        {
            byte[] fileBytes = File.ReadAllBytes(filePath);
            string base64Content = Convert.ToBase64String(fileBytes);
            string fileName = Path.GetFileName(filePath);
            string extension = Path.GetExtension(filePath).ToLower();

            string contentType = "application/octet-stream";
            if (extension == ".pdf") contentType = "application/pdf";
            else if (extension == ".txt") contentType = "text/plain";
            else if (extension == ".doc") contentType = "application/msword";
            else if (extension == ".docx") contentType = "application/vnd.openxmlformats-officedocument.wordprocessingml.document";
            else if (extension == ".jpg" || extension == ".jpeg") contentType = "image/jpeg";
            else if (extension == ".png") contentType = "image/png";
            else if (extension == ".tif" || extension == ".tiff") contentType = "image/tiff";

            var docRef = new DocumentReference
            {
                Status = "current",
                DocStatus = "final",
                Subject = new Reference
                {
                    ReferenceValue = $"Patient/{patientFhirId}"
                },
                Date = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ"),
                Description = fileName,
                Type = new CodeableConcept
                {
                    Coding = new List<Coding>
                    {
                        new Coding
                        {
                            System = "http://varian.com/fhir/CodeSystem/documentreference-type",
                            Code = docCode,
                            Display = documentType
                        }
                    }
                },
                Category = new List<CodeableConcept>
                {
                    new CodeableConcept
                    {
                        Coding = new List<Coding>
                        {
                            new Coding
                            {
                                Code = documentCategory,
                                Display = documentCategory
                            }
                        }
                    }
                },
                Content = new List<DocumentReferenceContent>
                {
                    new DocumentReferenceContent
                    {
                        Attachment = new DocInsertTest.FhirModels.Attachment
                        {
                            ContentType = contentType,
                            Data = base64Content,
                            Title = fileName,
                            Creation = DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ")
                        }
                    }
                },
                Author = new List<Reference>
                {
                    new Reference
                    {
                                                ReferenceValue = $"Practitioner/{practId}",
                                                Display = userId
                    }
                }
            };

            docRef.AddDocumentLocation(documentLocation);

            return docRef;
        }

        private static string PostDocumentReference(string baseUrl, HttpClient client, DocumentReference docRef)
        {
            string json = JsonConvert.SerializeObject(docRef, new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore,
                Formatting = Newtonsoft.Json.Formatting.Indented
            });

            Console.WriteLine("Posting DocumentReference:");
            Console.WriteLine(json);

            var content = new StringContent(json, Encoding.UTF8, "application/fhir+json");
            var response = client.PostAsync($"{baseUrl}/DocumentReference", content);
            var result = response.Result.Content.ReadAsStringAsync().Result;

            Console.WriteLine($"Response Status: {response.Result.StatusCode}");
            Console.WriteLine($"Response: {result}");

            if (response.Result.IsSuccessStatusCode)
            {
                if (String.IsNullOrEmpty(result))
                {
                    Console.WriteLine("No Result Text");
                    return String.Empty;
                }
                var responseJson = JObject.Parse(result);
                return responseJson["id"].ToString();
            }
            else
            {
                throw new Exception($"Failed to create DocumentReference: {result}");
            }
        }
    }
}
