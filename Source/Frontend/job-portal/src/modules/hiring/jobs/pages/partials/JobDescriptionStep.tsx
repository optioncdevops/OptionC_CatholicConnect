import type { ReactNode } from 'react'
import type { Control } from 'react-hook-form'
import { FormGrid, FormRichTextEditor, FormSection } from '@app/components/formControls'
import type { JobFormValues } from '../../types/Job.types'
import { JOB_HINTS } from '../../validators/Job.validator'

export interface JobDescriptionStepProps {
  /** The step bar (Back, Next, Save, Publish, Cancel), drawn as the footer of this step's panel. */
  footer?: ReactNode
  control: Control<JobFormValues>
}

/** Step 2, Description: About The Role (required) and the optional Responsibilities, Required and Preferred Qualifications and Benefits, each rich text. */
export function JobDescriptionStep({ footer, control }: JobDescriptionStepProps) {
  //#region Render
  return (
    <FormSection footer={footer} id="sectionJobDescription" title="Description" description={JOB_HINTS.richText}>
      <FormGrid cols={1}>
        <FormRichTextEditor control={control} id="txtaJobAboutRole" name="aboutRole" label="About The Role" required autoFocus placeholder="Enter about the role" minHeight={220} />
        <FormRichTextEditor control={control} id="txtaJobResponsibilities" name="responsibilities" label="Responsibilities" placeholder="Enter responsibilities" minHeight={180} />
        <FormRichTextEditor control={control} id="txtaJobRequiredQualifications" name="requiredQualifications" label="Required Qualifications" placeholder="Enter required qualifications" minHeight={180} />
        <FormRichTextEditor control={control} id="txtaJobPreferredQualifications" name="preferredQualifications" label="Preferred Qualifications" placeholder="Enter preferred qualifications" minHeight={180} />
        <FormRichTextEditor control={control} id="txtaJobBenefits" name="benefits" label="Benefits" placeholder="Enter benefits" minHeight={180} />
      </FormGrid>
    </FormSection>
  )
  //#endregion
}
