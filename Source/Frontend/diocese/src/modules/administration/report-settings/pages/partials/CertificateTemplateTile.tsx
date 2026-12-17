import { Ban, CheckCircle2, Copy, MoreHorizontal, Palette, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, ImagePreview, MenuDropdown, SecondaryCard, type MenuItemDef } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCertificateTemplateBanner } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { showsBanner, templatePictureCaption, templatePreview } from '../../utils/reportSettingUtils'

/** The props of one template tile: the template, whether the role may change it, whether a change is being saved, and the tile's actions. */
export interface CertificateTemplateTileProps {
  template: CertificateTemplate
  canWrite: boolean
  saving: boolean
  /** Asks to set the template for all the parishes of the diocese (the list confirms first). */
  onSetForAll: (template: CertificateTemplate) => void
  /** Asks to stop setting the template for all the parishes (the list confirms first). */
  onClearForAll: (template: CertificateTemplate) => void
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  onDesign: (template: CertificateTemplate) => void
  onDelete: (template: CertificateTemplate) => void
}

/**
 * One template of a sacrament tab, small enough for six in a row: a preview (the picture that ships with a built-in layout; for a diocese template its banner,
 * else a neutral placeholder captioned Custom Design, never the picture of the layout it started from), its name, its badges (Set For All Parishes, Default, Diocese) and, for a writer, Set For All Parishes on the
 * tile and one action menu: Copy on every template, Stop For All Parishes on the one set, and Design, Edit (name, description and banner) and Delete on a
 * diocese template. The template set for all parishes is highlighted.
 */
export function CertificateTemplateTile({ template, canWrite, saving, onSetForAll, onClearForAll, onOpenDialog, onDesign, onDelete }: CertificateTemplateTileProps) {
  //#region Hooks
  const banner = useCertificateTemplateBanner(template)
  const bannerUrl = useObjectUrl(banner.data)
  //#endregion

  //#region Functions
  const key = String(template.id)
  const dioceseItems: MenuItemDef[] = template.isCustom
    ? [
        { key: 'design', id: `menuItemDesignTemplate${key}`, label: 'Design', icon: <Icon as={Palette} />, onSelect: () => { onDesign(template) } },
        { key: 'edit', id: `menuItemEditTemplate${key}`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpenDialog({ kind: 'edit', template }) } },
      ]
    : []
  const items: MenuItemDef[] = [
    ...dioceseItems,
    { key: 'copy', id: `menuItemCopyTemplate${key}`, label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { onOpenDialog({ kind: 'copy', source: template }) } },
    ...(template.isSetForAllParishes ? [{ key: 'clear', id: `menuItemClearForAllTemplate${key}`, label: 'Stop For All Parishes', icon: <Icon as={Ban} />, onSelect: () => { onClearForAll(template) } }] : []),
    ...(template.isCustom ? [{ key: 'delete', id: `menuItemDeleteTemplate${key}`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(template) } }] : []),
  ]
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`cardTemplate${key}`}
      title={template.name}
      highlighted={template.isSetForAllParishes}
      actions={canWrite ? (
        <MenuDropdown
          id={`menuTemplate${key}`}
          items={items}
          render={(props) => <IconButton id={`ibtnTemplateActions${key}`} label={`${template.name} Actions`} size="sm" icon={<Icon as={MoreHorizontal} />} {...props} />}
        />
      ) : undefined}
      footer={
        <Row gap={2} justify="between" wrap>
          <Row gap={1} wrap>
            <Show when={template.isSetForAllParishes}><Badge tone="success" dot>Set For All Parishes</Badge></Show>
            <Show when={template.isDefault}><Badge tone="info">Default</Badge></Show>
            <Show when={template.isCustom}><Badge tone="primary">Diocese</Badge></Show>
          </Row>
          <Show when={canWrite && !template.isSetForAllParishes}>
            <Button id={`btnSetForAllTemplate${key}`} size="sm" variant="outline" startIcon={<Icon as={CheckCircle2} />} disabled={saving} onClick={() => { onSetForAll(template) }}>Set For All Parishes</Button>
          </Show>
        </Row>
      }
    >
      <ImagePreview id={`imgTemplate${key}`} src={showsBanner(template) ? bannerUrl : templatePreview(template)} alt={template.name} caption={templatePictureCaption(template)} fit="contain" loading={banner.isLoading} />
    </SecondaryCard>
  )
  //#endregion
}
