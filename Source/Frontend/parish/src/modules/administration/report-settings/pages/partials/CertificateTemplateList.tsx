import { useState } from 'react'
import { notify } from '@app/components/feedback'
import { Grid, Show, Text } from '@app/components/layout'
import { ConfirmDialog, SecondaryCard } from '@app/components/ui'
import { useDeleteCertificateTemplate, useSaveCertificateTemplate } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateDialogMode, SacramentSection } from '../../types/ReportSetting.types'
import { CertificateTemplateBannerModal } from './CertificateTemplateBannerModal'
import { CertificateTemplateTile } from './CertificateTemplateTile'

/** The props of one sacrament tab: the page title for the toast, the sacrament, its templates, whether the role may change them, and the page's actions. */
export interface CertificateTemplateListProps {
  pageTitle: string
  section: SacramentSection
  templates: CertificateTemplate[]
  canWrite: boolean
  /** Opens the template dialog (copy or edit). */
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  /** Opens a parish template in the certificate designer. */
  onDesign: (template: CertificateTemplate) => void
}

/**
 * One sacrament tab of Report Settings: every template the parish may print it with (the built-in layouts and its own designs) as small tiles, six in a row on a
 * wide screen, the one the parish prints first and highlighted. A writer makes a template the one the parish prints with Use (saved at once), copies any
 * template, designs, renames, gives a banner to or deletes (after a confirmation) a parish template; a Read Only role sees the tiles only.
 */
export function CertificateTemplateList({ pageTitle, section, templates, canWrite, onOpenDialog, onDesign }: CertificateTemplateListProps) {
  //#region Hooks
  const save = useSaveCertificateTemplate()
  const remove = useDeleteCertificateTemplate()
  //#endregion

  //#region States
  const [toDelete, setToDelete] = useState<CertificateTemplate | null>(null)
  const [bannerFor, setBannerFor] = useState<CertificateTemplate | null>(null)
  //#endregion

  //#region Handlers
  const handleUse = (template: CertificateTemplate) => {
    save.mutate({ sacramentType: section.sacramentType, templateId: template.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result) },
      onError: (e) => { notify.failure(pageTitle, e) },
    })
  }

  const confirmDelete = () => {
    if (!toDelete) return
    remove.mutate(toDelete.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToDelete(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToDelete(null) },
    })
  }
  //#endregion

  //#region Render
  return (
    <SecondaryCard id={`card${section.key}Templates`} title={section.title} description="The parish prints this certificate with the selected template. A copy never changes the template it was copied from.">
      <Show when={templates.length === 0}>
        <Text id={`txtNo${section.key}Templates`} tone="muted">No Templates Yet.</Text>
      </Show>
      <Show when={templates.length > 0}>
        <Grid cols={6}>
          {templates.map((template) => (
            <CertificateTemplateTile key={template.id} template={template} canWrite={canWrite} saving={save.isPending} onUse={handleUse} onOpenDialog={onOpenDialog} onDesign={onDesign} onDelete={setToDelete} onBanner={setBannerFor} />
          ))}
        </Grid>
      </Show>
      <Show when={bannerFor !== null}>
        {bannerFor && <CertificateTemplateBannerModal template={bannerFor} pageTitle={pageTitle} onClose={() => { setBannerFor(null) }} />}
      </Show>
      <ConfirmDialog
        id="dlgDeleteTemplate"
        open={toDelete !== null}
        title="Delete Template"
        message="Are you sure to delete this Template? Where it is chosen, the default template is printed again. This cannot be undone."
        recordName={toDelete?.name}
        confirmLabel="Delete"
        tone="danger"
        loading={remove.isPending}
        onConfirm={confirmDelete}
        onCancel={() => { setToDelete(null) }}
      />
    </SecondaryCard>
  )
  //#endregion
}
