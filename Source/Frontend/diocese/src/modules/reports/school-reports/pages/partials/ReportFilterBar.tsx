import type { ReactNode } from 'react'
import { DatePicker, InputField, MultiSelect, Select, toDropdownOptions } from '@app/components/formControls'
import { FilterAction, FilterBar } from '@app/components/layout'
import type { EffectiveReportFilters, ReportFilterErrors, ReportFilterKind, ReportFilterValues, ReportOptionLists } from '../../types/SchoolReport.types'
import { toStaffSelection } from '../../utils/schoolReportUtils'
import { DISABLED_TYPE_OPTIONS, MEAL_TYPE_OPTIONS, PROFILE_TYPE_OPTIONS, REPORT_FILTER_LIMITS, STUDENT_TYPE_OPTIONS, TRANSPORTATION_TYPE_OPTIONS } from '../../validators/SchoolReport.validator'

export interface ReportFilterBarProps {
  filters: readonly ReportFilterKind[]
  /** The values with their defaults filled in (what the controls show). */
  values: EffectiveReportFilters
  errors: ReportFilterErrors
  lists: ReportOptionLists
  /** The shared lists and the school's terms and grades are loading. */
  loadingOptions: boolean
  loadingSchoolOptions: boolean
  onChange: (patch: Partial<ReportFilterValues>) => void
  onSchoolChange: (schoolId: string) => void
  /** The Run and Download buttons. */
  actions: ReactNode
}

/** The filter row of a report screen (inside the page panel, no card of its own; `tight`, so the buttons line up with the bottom edge of the controls): the controls of the report's filters, then its buttons. */
export function ReportFilterBar({ filters, values, errors, lists, loadingOptions, loadingSchoolOptions, onChange, onSchoolChange, actions }: ReportFilterBarProps) {
  //#region Functions
  const has = (kind: ReportFilterKind) => filters.includes(kind)
  //#endregion

  //#region Render
  return (
    <FilterBar tight wide>
      {has('school') ? (
        <Select id="ddlSchool" label="School" placeholder="Select school" required clearable={false} options={lists.schools} value={values.schoolId} onChange={(value) => { onSchoolChange(value ?? '') }} loading={loadingOptions} error={errors.schoolId} />
      ) : null}
      {has('singleSchool') ? (
        <Select id="ddlSchool" label="School" placeholder="Select school" required clearable={false} options={lists.singleSchools} value={values.schoolId} onChange={(value) => { onSchoolChange(value ?? '') }} loading={loadingOptions} error={errors.schoolId} />
      ) : null}
      {has('schoolOrGroup') ? (
        <Select id="ddlSchoolOrGroup" label="School Or School Group" placeholder="Select school or school group" required clearable={false} options={lists.schoolsAndGroups} value={values.orgOrGroupId} onChange={(value) => { onChange({ orgOrGroupId: value ?? '' }) }} loading={loadingOptions} error={errors.orgOrGroupId} />
      ) : null}
      {has('reportDate') ? (
        <DatePicker name="dtpReportDate" label="Report Date" placeholder="Select report date" required format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" value={values.reportDate} onChange={(value) => { onChange({ reportDate: value }) }} error={errors.reportDate} />
      ) : null}
      {has('dateRange') ? (
        <>
          <DatePicker name="dtpStartDate" label="Start Date" placeholder="Select start date" required format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" value={values.startDate} onChange={(value) => { onChange({ startDate: value }) }} error={errors.startDate} />
          <DatePicker name="dtpEndDate" label="End Date" placeholder="Select end date" required format="MM/dd/yyyy" outputFormat="yyyy-MM-dd" value={values.endDate} onChange={(value) => { onChange({ endDate: value }) }} error={errors.endDate} />
        </>
      ) : null}
      {has('year') ? (
        <Select id="ddlYear" label="Year" placeholder="Select year" required clearable={false} options={lists.years} value={values.year} onChange={(value) => { onChange({ year: value ?? '' }) }} loading={loadingOptions} error={errors.year} />
      ) : null}
      {has('gradeLevels') ? (
        <MultiSelect name="ddlGradeLevels" label="Grade Levels" placeholder="Select grade levels" required options={toDropdownOptions(lists.gradeLevels)} value={values.gradeLevels} onValueChange={(value) => { onChange({ gradeLevels: value }) }} error={errors.gradeLevels} />
      ) : null}
      {has('gradeRange') ? (
        <>
          <InputField id="txtMinGrade" label="Min Grade" placeholder="Enter min grade" required inputMode="decimal" maxLength={REPORT_FILTER_LIMITS.gradeTextLength} value={values.minGrade} onChange={(event) => { onChange({ minGrade: event.target.value }) }} error={errors.minGrade} />
          <InputField id="txtMaxGrade" label="Max Grade" placeholder="Enter max grade" required inputMode="decimal" maxLength={REPORT_FILTER_LIMITS.gradeTextLength} value={values.maxGrade} onChange={(event) => { onChange({ maxGrade: event.target.value }) }} error={errors.maxGrade} />
        </>
      ) : null}
      {has('term') ? (
        <Select id="ddlTerm" label="Term" placeholder="Select term" required clearable={false} options={lists.terms} value={values.termId} onChange={(value) => { onChange({ termId: value ?? '' }) }} loading={loadingSchoolOptions} disabled={values.schoolId === ''} error={errors.termId} />
      ) : null}
      {has('schoolGradeLevels') ? (
        <MultiSelect name="ddlSchoolGradeLevels" label="Grade Levels" placeholder="Select grade levels" required options={toDropdownOptions(lists.schoolGradeLevels)} value={values.schoolGradeLevels} onValueChange={(value) => { onChange({ schoolGradeLevels: value }) }} disabled={values.schoolId === ''} error={errors.schoolGradeLevels} />
      ) : null}
      {has('transportationType') ? (
        <Select id="ddlTransportationType" label="Transportation Type" placeholder="Select transportation type" required clearable={false} options={[...TRANSPORTATION_TYPE_OPTIONS]} value={values.transportationType} onChange={(value) => { onChange({ transportationType: value ?? '' }) }} error={errors.transportationType} />
      ) : null}
      {has('mealType') ? (
        <Select id="ddlMealType" label="Meal Type" placeholder="Select meal type" required clearable={false} options={[...MEAL_TYPE_OPTIONS]} value={values.mealType} onChange={(value) => { onChange({ mealType: value ?? '' }) }} error={errors.mealType} />
      ) : null}
      {has('monthCount') ? (
        <InputField id="txtMonthsBack" label="Months Back" placeholder="Enter months back" required validationRule="digitsOnly" inputMode="numeric" maxLength={REPORT_FILTER_LIMITS.monthCountTextLength} value={values.monthCount} onChange={(event) => { onChange({ monthCount: event.target.value }) }} error={errors.monthCount} />
      ) : null}
      {has('profile') ? (
        <>
          <Select id="ddlProfileSection" label="Profile Section" placeholder="Select profile section" required clearable={false} options={[...PROFILE_TYPE_OPTIONS]} value={values.profileType} onChange={(value) => { onChange({ profileType: value ?? '' }) }} error={errors.profileType} />
          <Select id="ddlStudentGroup" label="Group" placeholder="Select group" required clearable={false} options={[...STUDENT_TYPE_OPTIONS]} value={values.studentType} onChange={(value) => { onChange({ studentType: value ?? '' }) }} error={errors.studentType} />
          <Select id="ddlIncludeDisabledUsers" label="Include Disabled Users" placeholder="Select include disabled users" required clearable={false} options={[...DISABLED_TYPE_OPTIONS]} value={values.disabledType} onChange={(value) => { onChange({ disabledType: value ?? '' }) }} error={errors.disabledType} />
        </>
      ) : null}
      {has('staff') ? (
        <MultiSelect name="ddlStaffMembers" label="Staff Members" placeholder="Select staff members" required options={toDropdownOptions(lists.staff)} value={lists.staff.length === 0 ? [] : values.staffIds} onValueChange={(value) => { onChange({ staffIds: toStaffSelection(values.staffIds, value) }) }} disabled={values.schoolId === ''} error={errors.staffIds} />
      ) : null}
      <FilterAction>{actions}</FilterAction>
    </FilterBar>
  )
  //#endregion
}
