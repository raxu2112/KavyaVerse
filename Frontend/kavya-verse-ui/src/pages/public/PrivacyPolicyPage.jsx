export default function PrivacyPolicyPage() {
  return (
    <div className="mx-auto max-w-4xl px-4 py-12 sm:px-6">
      <div className="rounded-3xl border border-[#C8A569] bg-[#F7ECCE] p-8 shadow-sm dark:border-[#4B3621] dark:bg-[#1E1510] sm:p-12">
        <h1 className="font-display text-4xl font-bold">Privacy Policy</h1>
        <div className="mt-6 space-y-4 text-sm leading-relaxed text-[#5E4226] dark:text-[#C4AC86]">
          <p>KavyaVerse protects your manuscripts and personal data with strict server-side authorization and encryption in transit.</p>
          <p><strong>Private Poems:</strong> Content marked Private is accessible only to you and readers you explicitly approve on a per-poem basis. Private writings never appear in public search, categories, or writer profiles.</p>
          <p><strong>Authentication Tokens:</strong> Long-lived refresh sessions are stored in HttpOnly cookies and hashed in SQL Server; passwords are salted and hashed with ASP.NET Core Identity.</p>
        </div>
      </div>
    </div>
  );
}
