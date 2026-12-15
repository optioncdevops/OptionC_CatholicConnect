/** The sacraments a certificate is printed for (Parish API `CertificateSacrament`): 1 Baptism, 2 First Holy Communion, 3 Confirmation, 4 Matrimony. */
export type CertificateSacrament = 1 | 2 | 3 | 4

/** One certificate template the parish can use (`CertificateTemplateResult`): a built-in layout, a design of its diocese or one of the parish's own. */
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
  /** The template belongs to the parish's diocese: read only here, the parish may use it or copy it. */
  isDiocese: boolean
  /** The parish prints this template because its diocese set it for all its parishes (the parish has no own choice for the sacrament). */
  isSetByDiocese: boolean
  /** A parish or diocese template has a banner image (its tile shows it; `GetCertificateTemplateBanner` serves it). */
  hasBanner: boolean
  /** The built-in code a parish or diocese template started from (its tile shows that picture when it has no banner), or null. */
  baseCode: string | null
  /** When a parish template was last changed (UTC ISO), or null for a built-in template. */
  modifiedAt: string | null
}

/** The template a parish chooses for one sacrament (`CertificateTemplateDTO`). */
export interface CertificateTemplateInput {
  sacramentType: CertificateSacrament
  templateId: number
}

/**
 * A new parish template (`CertificateTemplateCreateDTO`, multipart): blank (`sourceTemplateId` null) or an independent copy of a template the parish can use. A copy
 * gets its own copy of the source's banner unless a new `banner` is sent.
 */
export interface CertificateTemplateCreateInput {
  sacramentType: number
  name: string
  description: string | null
  sourceTemplateId: number | null
  banner: File | null
}

/** The new name, description and banner of a parish template (`CertificateTemplateUpdateDTO`, multipart); `removeBanner` is ignored when a new banner is sent. */
export interface CertificateTemplateUpdateInput {
  id: number
  name: string
  description: string | null
  banner: File | null
  removeBanner: boolean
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
  /** A new banner image (at most one file), or none to keep the current one (on a copy: the source's). */
  banner: File[]
  /** Edit only: the current banner is removed (when no new one is chosen). */
  removeBanner: boolean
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
