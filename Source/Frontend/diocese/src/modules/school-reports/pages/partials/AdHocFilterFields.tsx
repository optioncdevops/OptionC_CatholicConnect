import type { Control } from 'react-hook-form'
import { FormCheckboxGroup, FormGrid, FormMultiSelect, FormRadioGroup, FormSelect } from '@app/components/form'
import type { AdHocDefinition, AdHocFormValues, AdHocType } from '../../types/AdHocReport.types'
import {
  ACTIVE_OPTIONS,
  CUSTOMER_FILTER_OPTIONS,
  GENDER_OPTIONS,
  RELATIONSHIP_OPTIONS,
  RELIGIOUS_STATUS_OPTIONS,
  SCHOOL_TYPE_OPTIONS,
  STAFF_TYPE_OPTIONS,
  STUDENT_TYPE_FILTER_OPTIONS,
  TEACHES_OPTIONS,
  VIRTUS_OPTIONS,
  YOUNGEST_OLDEST_OPTIONS,
} from '../../validators/AdHocReport.validator'

export interface AdHocFilterFieldsProps {
  control: Control<AdHocFormValues>
  type: AdHocType
  definition: AdHocDefinition
}

/** The filters of an ad hoc report type (legacy "Report Filters"): the school or school group, then the type's own choices. */
export function AdHocFilterFields({ control, type, definition }: AdHocFilterFieldsProps) {
  //#region Render
  return (
    <FormGrid cols={3}>
      {type !== 'school' ? (
        <FormSelect id="ddlAdHocSchoolOrGroup" control={control} name="orgOrGroupId" label="School Or School Group" placeholder="Select school or school group" required clearable={false} options={definition.schoolOptions} />
      ) : null}
      {type === 'student' ? (
        <>
          <FormCheckboxGroup id="chkStudentTypes" control={control} name="studentTypes" legend="Student Type" required inline options={[...STUDENT_TYPE_FILTER_OPTIONS]} />
          <FormMultiSelect id="ddlAdHocGroups" control={control} name="groups" label="Grade Levels And Groups" placeholder="Select grade levels and groups" options={definition.groupOptions} />
          <FormMultiSelect id="ddlAdHocReligions" control={control} name="religions" label="Religion" placeholder="Select religion" options={definition.religionOptions} />
          <FormRadioGroup id="rdoGender" control={control} name="gender" legend="Gender" inline options={[...GENDER_OPTIONS]} />
          <FormRadioGroup id="rdoYoungestOldest" control={control} name="youngestOldest" legend="Youngest Or Oldest" inline options={[...YOUNGEST_OLDEST_OPTIONS]} />
          <FormRadioGroup id="rdoActive" control={control} name="active" legend="Active" inline options={[...ACTIVE_OPTIONS]} />
        </>
      ) : null}
      {type === 'parent' ? (
        <>
          <FormMultiSelect id="ddlAdHocGroups" control={control} name="groups" label="Grade Levels And Groups" placeholder="Select grade levels and groups" options={definition.groupOptions} />
          <FormMultiSelect id="ddlAdHocReligions" control={control} name="religions" label="Religions" placeholder="Select religions" options={definition.religionOptions} />
          <FormRadioGroup id="rdoRelationship" control={control} name="relationship" legend="Relationship Type" inline options={[...RELATIONSHIP_OPTIONS]} />
          <FormRadioGroup id="rdoVirtus" control={control} name="virtus" legend="Virtus Compliance" inline options={[...VIRTUS_OPTIONS]} />
          <FormRadioGroup id="rdoGender" control={control} name="gender" legend="Gender" inline options={[...GENDER_OPTIONS]} />
          <FormRadioGroup id="rdoActive" control={control} name="active" legend="Active" inline options={[...ACTIVE_OPTIONS]} />
        </>
      ) : null}
      {type === 'staff' ? (
        <>
          <FormRadioGroup id="rdoTeaches" control={control} name="teaches" legend="Teaches" inline options={[...TEACHES_OPTIONS]} />
          <FormRadioGroup id="rdoStaffType" control={control} name="staffType" legend="Staff Type" inline options={[...STAFF_TYPE_OPTIONS]} />
          <FormRadioGroup id="rdoReligiousStatus" control={control} name="religiousStatus" legend="Religious Status" inline options={[...RELIGIOUS_STATUS_OPTIONS]} />
          <FormRadioGroup id="rdoActive" control={control} name="active" legend="Active" inline options={[...ACTIVE_OPTIONS]} />
        </>
      ) : null}
      {type === 'school' ? (
        <>
          <FormRadioGroup id="rdoSchoolType" control={control} name="schoolType" legend="School Type" inline options={[...SCHOOL_TYPE_OPTIONS]} />
          <FormRadioGroup id="rdoCustomerStatus" control={control} name="customerFilter" legend="Customer Status" inline options={[...CUSTOMER_FILTER_OPTIONS]} />
        </>
      ) : null}
    </FormGrid>
  )
  //#endregion
}
