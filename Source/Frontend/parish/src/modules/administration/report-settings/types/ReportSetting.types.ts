/** The sacraments a certificate is printed for (Parish API `CertificateSacrament`): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony. */
export type CertificateSacrament = 1 | 2 | 3 | 4

/** One certificate template the parish can use (`CertificateTemplateResult`): a built-in layout or one of the parish's own designs. */
export interface CertificateTemplate {
  id: number
  sacramentType: CertificateSacrament
  code: string
  name: string
  description: string | null
  isDefault: boolean
  isSelected: boolean
  /** The template belongs to the parish: it is designed in the certificate designer and may be renamed and deleted. */
  isCustom: boolean
  /** A parish template has a banner image (its tile shows it; `GetCertificateTemplateBanner` serves it). */
  hasBanner: boolean
  /** When a parish template was last changed (UTC ISO), or null for a built-in template. */
  modifiedAt: string | null
}

/** The template a parish chooses for one sacrament (`CertificateTemplateDTO`). */
export interface CertificateTemplateInput {
  sacramentType: CertificateSacrament
  templateId: number
}

/** A new parish template (`CertificateTemplateCreateDTO`): blank (`sourceTemplateId` null) or an independent copy of a template the parish can use. */
export interface CertificateTemplateCreateInput {
  sacramentType: number
  name: string
  description: string | null
  sourceTemplateId: number | null
}

/** The new name and description of a parish template (`CertificateTemplateUpdateDTO`). */
export interface CertificateTemplateUpdateInput {
  id: number
  name: string
  description: string | null
}

/** The template the API created (`CertificateTemplateCreateResult`): the page opens it in the designer. */
export interface CertificateTemplateCreated {
  id: number | null
  code: string | null
}

/** The form of the New Template, Copy Template and Edit Template dialog; the sacrament and the template to copy as text (a select value is a string). */
export interface CertificateTemplateDetailsFormValues {
  sacramentType: string
  /** The template to copy, or '' for a blank certificate. */
  sourceTemplateId: string
  name: string
  description: string
}

/** What the template dialog does: create a template (blank or a copy chosen in the form), copy a given template, or edit a parish template. */
export type CertificateTemplateDialogMode =
  | { kind: 'create' }
  | { kind: 'copy'; source: CertificateTemplate }
  | { kind: 'edit'; template: CertificateTemplate }

/** One card of the page: its sacrament, its title and the key its control ids are built from (`formBaptismTemplate`). */
export interface SacramentSection {
  sacramentType: CertificateSacrament
  title: string
  key: string
}

/** The control types of the DevExpress designer's toolbox (`ControlsFactory.controlsMap`): only `isToolboxItem` is changed here. */
export interface DesignerControlsFactory {
  controlsMap: Partial<Record<string, { isToolboxItem?: boolean }>>
}

/** The payload of the designer's CustomizeToolbox callback. */
export interface DesignerToolboxEvent {
  args: { ControlsFactory: DesignerControlsFactory }
}

/** A menu action of the designer; only its visibility and its place (`'menu'` or `'toolbar'`) are changed here. */
export interface DesignerMenuAction {
  visible?: unknown
  container?: string
}

/** The payload of the designer's CustomizeMenuActions callback. */
export interface DesignerMenuEvent {
  args: { GetById: (actionId: string) => DesignerMenuAction | null | undefined }
}
