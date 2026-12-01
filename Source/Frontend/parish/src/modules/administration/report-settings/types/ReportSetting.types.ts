/** The sacraments a certificate is printed for (Parish API `CertificateSacrament`): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony. */
export type CertificateSacrament = 1 | 2 | 3 | 4

/** One certificate template of the Report Settings list (`CertificateTemplateResult`). */
export interface CertificateTemplate {
  id: number
  sacramentType: CertificateSacrament
  code: string
  name: string
  description: string | null
  isDefault: boolean
  isSelected: boolean
}

/** The template a parish chooses for one sacrament (`CertificateTemplateDTO`). */
export interface CertificateTemplateInput {
  sacramentType: CertificateSacrament
  templateId: number
}

/** The form of one sacrament card: the chosen template id as text (a radio value is a string). */
export interface CertificateTemplateFormValues {
  templateId: string
}

/** One card of the page: its sacrament, its title and the key its control ids are built from (`formBaptismTemplate`). */
export interface SacramentSection {
  sacramentType: CertificateSacrament
  title: string
  key: string
}
