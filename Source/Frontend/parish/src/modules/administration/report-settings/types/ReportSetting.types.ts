/** The sacraments a certificate is printed for (Parish API `CertificateSacrament`): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony. */
export type CertificateSacrament = 1 | 2 | 3 | 4

/** One certificate template of the Report Settings list (`CertificateTemplateResult`): a catalog layout or one of the parish's own. */
export interface CertificateTemplate {
  id: number
  sacramentType: CertificateSacrament
  code: string
  name: string
  description: string | null
  isDefault: boolean
  isSelected: boolean
  /** The parish's own template (it may be deleted); false for a catalog layout. */
  isCustom: boolean
  /** The template has a preview image (`GetCertificateTemplateImage`). */
  hasImage: boolean
}

/** The template a parish chooses for one sacrament (`CertificateTemplateDTO`). */
export interface CertificateTemplateInput {
  sacramentType: CertificateSacrament
  templateId: number
}

/** A custom template of the parish (`CustomCertificateTemplateDTO`, multipart): the image is required (the form schema and the API validator check it). */
export interface CustomCertificateTemplateInput {
  sacramentType: CertificateSacrament
  name: string
  description: string
  image: File | undefined
}

/** The Add Template form: the sacrament as text (a select value is a string) and the chosen image as the dropzone's file list. */
export interface CustomCertificateTemplateFormValues {
  sacramentType: string
  name: string
  description: string
  image: File[]
}

/** The state the Add Template page is opened with: the sacrament of the tab it was opened from. */
export interface CertificateTemplateRouteState {
  sacramentType?: CertificateSacrament
}

/** One tab of the page: its sacrament, its label and the key its control ids are built from (`tabBaptism`). */
export interface SacramentSection {
  sacramentType: CertificateSacrament
  title: string
  key: string
}
