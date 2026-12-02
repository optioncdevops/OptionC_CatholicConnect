namespace CatholicConnect.Report.API.Reports
{
    /// <summary>
    /// A certificate design the designer asks to save (ViewerLayoutStore.SetDataAsync), checked by CertificateLayoutDraftValidator before it is stored: the
    /// deserialized report, the data type of its certificate and the size of its layout.
    /// </summary>
    /// <param name="Report">The design as DevExpress deserialized it.</param>
    /// <param name="DataType">The Result type the certificate is bound to (LayoutFactory.GetDataType).</param>
    /// <param name="Size">The size of the layout (REPX XML) in bytes.</param>
    public sealed record CertificateLayoutDraft(XtraReport Report, Type DataType, int Size);
}
