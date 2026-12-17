import { useState } from 'react'
import { notify } from '@app/components/feedback'
import { Grid, Show, Text } from '@app/components/layout'
import { ConfirmDialog, SecondaryCard } from '@app/components/ui'
import { useClearCertificateTemplateForAllParishes, useDeleteCertificateTemplate, useSetCertificateTemplateForAllParishes } from '../../hooks/useReportSettings'
import type { CertificateTemplate, CertificateTemplateDialogMode, SacramentSection } from '../../types/ReportSetting.types'
import { CertificateTemplateTile } from './CertificateTemplateTile'

/** The delete confirmation of a diocese template. */
const DELETE_MESSAGE = 'Delete this template? Parishes that print it print their default template again. This cannot be undone.'

/** The delete confirmation of the template set for all parishes: the diocese-wide choice goes with it. */
const DELETE_SET_FOR_ALL_MESSAGE = 'Delete this template? It is the template set for all parishes, so that diocese-wide choice is removed too and every parish that did not choose another template prints its default template again. This cannot be undone.'

/** The props of one sacrament tab: the page title for the toast, the sacrament, its templates, whether the role may change them, and the page's actions. */
export interface CertificateTemplateListProps {
  pageTitle: string
  section: SacramentSection
  templates: CertificateTemplate[]
  canWrite: boolean
  /** Opens the template dialog (copy or edit). */
  onOpenDialog: (mode: CertificateTemplateDialogMode) => void
  /** Opens a diocese template in the certificate designer. */
  onDesign: (template: CertificateTemplate) => void
}

/**
 * One sacrament tab of the diocese's Report Settings: every template the diocese may use (the built-in layouts and its own designs) as small tiles, six in a row
 * on a wide screen, the one set for all parishes first and highlighted. A writer sets a template for all the parishes of the diocese (after a confirmation: every
 * parish then prints this certificate with it, and each parish may still choose another on its own Report Settings page), stops that, copies any template (its
 * banner too), designs, edits (name, description, banner) or deletes (after a confirmation) a diocese template; a Read Only role sees the tiles only.
 */
export function CertificateTemplateList({ pageTitle, section, templates, canWrite, onOpenDialog, onDesign }: CertificateTemplateListProps) {
  //#region Hooks
  const setForAll = useSetCertificateTemplateForAllParishes()
  const clearForAll = useClearCertificateTemplateForAllParishes()
  const remove = useDeleteCertificateTemplate()
  //#endregion

  //#region States
  const [toSet, setToSet] = useState<CertificateTemplate | null>(null)
  const [toClear, setToClear] = useState<CertificateTemplate | null>(null)
  const [toDelete, setToDelete] = useState<CertificateTemplate | null>(null)
  //#endregion

  //#region Handlers
  const confirmSet = () => {
    if (!toSet) return
    setForAll.mutate({ templateId: toSet.id }, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToSet(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToSet(null) },
    })
  }

  const confirmClear = () => {
    if (!toClear) return
    clearForAll.mutate(toClear.id, {
      onSuccess: (result) => { notify.result(pageTitle, result); setToClear(null) },
      onError: (e) => { notify.failure(pageTitle, e); setToClear(null) },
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
    <SecondaryCard id={`card${section.key}Templates`} title={section.title} description="The template set for all parishes is the one every parish of the diocese prints this certificate with, until a parish chooses another. A copy never changes the template it was copied from.">
      <Show when={templates.length === 0}>
        <Text id={`txtNo${section.key}Templates`} tone="muted">No Templates Yet.</Text>
      </Show>
      <Show when={templates.length > 0}>
        <Grid cols={6}>
          {templates.map((template) => (
            <CertificateTemplateTile key={template.id} template={template} canWrite={canWrite} saving={setForAll.isPending || clearForAll.isPending} onSetForAll={setToSet} onClearForAll={setToClear} onOpenDialog={onOpenDialog} onDesign={onDesign} onDelete={setToDelete} />
          ))}
        </Grid>
      </Show>
      <ConfirmDialog
        id="dlgSetTemplateForAllParishes"
        open={toSet !== null}
        title="Set For All Parishes"
        message="Set this template for all parishes of the diocese? Every parish then prints this certificate with it, and the choice each parish made for this certificate is replaced. A parish can still choose another template afterwards."
        recordName={toSet?.name}
        confirmLabel="Set For All Parishes"
        loading={setForAll.isPending}
        onConfirm={confirmSet}
        onCancel={() => { setToSet(null) }}
      />
      <ConfirmDialog
        id="dlgClearTemplateForAllParishes"
        open={toClear !== null}
        title="Stop For All Parishes"
        message="Stop setting this template for all parishes? Parishes that did not choose another template print their default template again."
        recordName={toClear?.name}
        confirmLabel="Stop"
        loading={clearForAll.isPending}
        onConfirm={confirmClear}
        onCancel={() => { setToClear(null) }}
      />
      <ConfirmDialog
        id="dlgDeleteTemplate"
        open={toDelete !== null}
        title="Delete Template"
        message={toDelete?.isSetForAllParishes ? DELETE_SET_FOR_ALL_MESSAGE : DELETE_MESSAGE}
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
