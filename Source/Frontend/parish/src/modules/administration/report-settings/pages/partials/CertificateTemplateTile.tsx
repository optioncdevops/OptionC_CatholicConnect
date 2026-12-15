import { CheckCircle2, Copy, MoreHorizontal, Palette, Pencil, Trash2 } from '@app/components/icons/fontAwesome'
import { Row, Show } from '@app/components/layout'
import { Badge, Button, Icon, IconButton, ImagePreview, MenuDropdown, SecondaryCard, type MenuItemDef } from '@app/components/ui'
import { useObjectUrl } from '@app/hooks/useObjectUrl'
import { useCertificateTemplateBanner } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateDialogMode } from '../../types/ReportSetting.types'
import { showsBanner, templatePreview } from '../../utils/reportSettingUtils'

/** The props of one template tile: the template, whether the role may change it, whether a choice is being saved, and the tile's actions. */
export interface CertificateTemplateTileProps {
  template: CertificateTemplate
  canWrite: boolean
  saving: boolean
  onUse: (template: CertificateTemplate) => void
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  onDesign: (template: CertificateTemplate) => void
  onDelete: (template: CertificateTemplate) => void
}

/**
 * One template of a sacrament tab, small enough for six in a row: a preview (the banner of a parish or diocese template, else the picture that ships with the
 * built-in layout it is or started from, else a placeholder), its name, its badges (Selected, Set By Diocese, Default, Diocese, Parish) and, for a writer, Use on
 * the tile and one action menu: Copy on every template, and Design, Edit (name, description and banner) and Delete on a parish template. A diocese template
 * is read only here: the parish uses it or copies it. The template the parish prints is highlighted.
 */
export function CertificateTemplateTile({ template, canWrite, saving, onUse, onOpenDialog, onDesign, onDelete }: CertificateTemplateTileProps) {
  //#region Hooks
  const banner = useCertificateTemplateBanner(template)
  const bannerUrl = useObjectUrl(banner.data)
  //#endregion

  //#region Functions
  const key = String(template.id)
  const parishItems: MenuItemDef[] = template.isCustom
    ? [
        { key: 'design', id: `menuItemDesignTemplate${key}`, label: 'Design', icon: <Icon as={Palette} />, onSelect: () => { onDesign(template) } },
        { key: 'edit', id: `menuItemEditTemplate${key}`, label: 'Edit', icon: <Icon as={Pencil} />, onSelect: () => { onOpenDialog({ kind: 'edit', template }) } },
      ]
    : []
  const items: MenuItemDef[] = [
    ...parishItems,
    { key: 'copy', id: `menuItemCopyTemplate${key}`, label: 'Copy', icon: <Icon as={Copy} />, onSelect: () => { onOpenDialog({ kind: 'copy', source: template }) } },
    ...(template.isCustom ? [{ key: 'delete', id: `menuItemDeleteTemplate${key}`, label: 'Delete', icon: <Icon as={Trash2} />, tone: 'danger' as const, onSelect: () => { onDelete(template) } }] : []),
  ]
  //#endregion

  //#region Render
  return (
    <SecondaryCard
      id={`cardTemplate${key}`}
      title={template.name}
      highlighted={template.isSelected}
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
            <Show when={template.isSelected}><Badge tone="success" dot>Selected</Badge></Show>
            <Show when={template.isSetByDiocese}><Badge tone="primary">Set By Diocese</Badge></Show>
            <Show when={template.isDefault}><Badge tone="info">Default</Badge></Show>
            <Show when={template.isDiocese}><Badge tone="primary">Diocese</Badge></Show>
            <Show when={template.isCustom}><Badge tone="gold">Parish</Badge></Show>
          </Row>
          <Show when={canWrite && !template.isSelected}>
            <Button id={`btnUseTemplate${key}`} size="sm" variant="outline" startIcon={<Icon as={CheckCircle2} />} disabled={saving} onClick={() => { onUse(template) }}>Use</Button>
          </Show>
        </Row>
      }
    >
      <ImagePreview id={`imgTemplate${key}`} src={showsBanner(template) ? bannerUrl : templatePreview(template)} alt={template.name} caption={template.description ?? template.code} fit="contain" loading={banner.isLoading} />
    </SecondaryCard>
  )
  //#endregion
}
