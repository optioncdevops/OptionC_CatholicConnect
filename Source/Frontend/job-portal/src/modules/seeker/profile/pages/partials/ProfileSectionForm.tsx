import { useState, type FormEventHandler, type ReactNode } from 'react'
import { Save, X } from '@app/components/icons/fontAwesome'
import { Form, FormActions, FormSection } from '@app/components/formControls'
import { Button, Icon, UnsavedChangesDialog } from '@app/components/ui'

export interface ProfileSectionFormProps {
  /** The stem of the ids (`Experience`: `formProfileExperience`, `sectionProfileExperience`, `btnSaveProfileExperience`). */
  name: string
  title: string
  description?: string
  pageTitle: string
  onSubmit: FormEventHandler<HTMLFormElement>
  /** The API's message of a refused save. */
  error?: string
  dirty: boolean
  submitting: boolean
  /** Back to the read view (after a save, or Cancel). */
  onClose: () => void
  children: ReactNode
}

/**
 * The Edit form of one My Profile section: the section card with its fields, then Save and Cancel (rule F-21). Cancel with unsaved changes asks "Discard
 * Changes?" first; leaving the page with unsaved changes is asked by the shared `Form`.
 */
export function ProfileSectionForm({ name, title, description, pageTitle, onSubmit, error, dirty, submitting, onClose, children }: ProfileSectionFormProps) {
  //#region States
  const [asking, setAsking] = useState(false)
  //#endregion

  //#region Handlers
  const cancel = () => {
    if (dirty) setAsking(true)
    else onClose()
  }
  //#endregion

  //#region Render
  return (
    <>
      <Form id={`formProfile${name}`} onSubmit={onSubmit} error={error} errorTitle={pageTitle} dirty={dirty} submitting={submitting}>
        <FormSection id={`sectionProfile${name}`} title={title} description={description} level="secondary">
          {children}
        </FormSection>
        <FormActions>
          <Button startIcon={<Icon as={Save} />} id={`btnSaveProfile${name}`} type="submit" variant="primary" loading={submitting}>Save</Button>
          <Button startIcon={<Icon as={X} />} id={`btnCancelProfile${name}`} variant="outline" onClick={cancel} disabled={submitting}>Cancel</Button>
        </FormActions>
      </Form>
      <UnsavedChangesDialog id="dlgDiscardChanges" open={asking} onConfirm={() => { setAsking(false); onClose() }} onCancel={() => { setAsking(false) }} />
    </>
  )
  //#endregion
}
