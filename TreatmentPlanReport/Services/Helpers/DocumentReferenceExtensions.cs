using System.Collections.Generic;

namespace DocInsertTest.FhirModels
{
    public static class DocumentReferenceExtensions
    {
        // Extension URLs
        public const string SupervisorExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/documentreference-supervisor";
        public const string AuthenticatedExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/documentreference-authenticated";
        public const string SignatureExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/documentreference-signature";
        public const string TemplateNameExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/documentreference-templateName";
        public const string DocumentLocationExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/documentreference-documentLocation";
        public const string LoginInstitutionExtensionUrl = "http://varian.com/fhir/v1/StructureDefinition/login-institution";

        /// <summary>
        /// Adds the Document Location extension (REQUIRED)
        /// </summary>
        public static void AddDocumentLocation(this DocumentReference docRef, string location)
        {
            if (docRef.Extension == null)
                docRef.Extension = new List<Extension>();

            docRef.Extension.Add(new Extension
            {
                Url = DocumentLocationExtensionUrl,
                ValueString = location
            });
        }

        /// <summary>
        /// Adds the Document Supervisor extension
        /// </summary>
        public static void AddSupervisor(this DocumentReference docRef, string practitionerId)
        {
            if (docRef.Extension == null)
                docRef.Extension = new List<Extension>();

            docRef.Extension.Add(new Extension
            {
                Url = SupervisorExtensionUrl,
                ValueReference = new Reference
                {
                    ReferenceValue = $"Practitioner/{practitionerId}"
                }
            });
        }

        /// <summary>
        /// Adds the Document Approval Date extension
        /// </summary>
        public static void AddAuthenticatedDate(this DocumentReference docRef, string dateTime)
        {
            if (docRef.Extension == null)
                docRef.Extension = new List<Extension>();

            docRef.Extension.Add(new Extension
            {
                Url = AuthenticatedExtensionUrl,
                ValueDateTime = dateTime
            });
        }

        /// <summary>
        /// Adds the Document Template extension
        /// </summary>
        public static void AddTemplateName(this DocumentReference docRef, string templateName)
        {
            if (docRef.Extension == null)
                docRef.Extension = new List<Extension>();

            docRef.Extension.Add(new Extension
            {
                Url = TemplateNameExtensionUrl,
                ValueString = templateName
            });
        }

        /// <summary>
        /// Adds the Login Institution extension
        /// </summary>
        public static void AddLoginInstitution(this DocumentReference docRef, string organizationId)
        {
            if (docRef.Extension == null)
                docRef.Extension = new List<Extension>();

            docRef.Extension.Add(new Extension
            {
                Url = LoginInstitutionExtensionUrl,
                ValueReference = new Reference
                {
                    ReferenceValue = $"Organization/{organizationId}"
                }
            });
        }
    }
}
