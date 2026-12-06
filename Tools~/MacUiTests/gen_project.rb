# Generates NtkMacUiTests.xcodeproj: a minimal macOS host app (NtkMacUiTestHost) and the UI test bundle
# (NtkMacUiTests) whose single long test method is the UI helper for the Unity macOS player tests.
#   ruby gen_project.rb            (run in this folder; writes NtkMacUiTests.xcodeproj)
# The project is generated rather than hand-edited so that it stays small and reviewable; the generated
# project is committed as well, so the VM only needs Xcode.
require 'xcodeproj'
require 'fileutils'

here = __dir__
path = File.join(here, 'NtkMacUiTests.xcodeproj')
FileUtils.rm_rf(path)
p = Xcodeproj::Project.new(path)

host = p.new_target(:application, 'NtkMacUiTestHost', :osx, '15.0')
tests = p.new_target(:ui_test_bundle, 'NtkMacUiTests', :osx, '15.0')
tests.add_dependency(host)

def add_sources(project, target, folder)
  group = project.main_group.new_group(File.basename(folder), File.basename(folder))
  Dir.glob(File.join(folder, '*.swift')).sort.each do |f|
    target.add_file_references([group.new_reference(File.basename(f))])
  end
end
add_sources(p, host, File.join(here, 'NtkMacUiTestHost'))
add_sources(p, tests, File.join(here, 'NtkMacUiTests'))

common = {
  'SWIFT_VERSION' => '5.0',
  'MACOSX_DEPLOYMENT_TARGET' => '15.0',
  'GENERATE_INFOPLIST_FILE' => 'YES',
  'CODE_SIGN_STYLE' => 'Manual',
  'CODE_SIGN_IDENTITY' => '-',
  'DEVELOPMENT_TEAM' => '',
  'ENABLE_HARDENED_RUNTIME' => 'NO',
}
host.build_configurations.each do |c|
  c.build_settings.merge!(common)
  c.build_settings['PRODUCT_BUNDLE_IDENTIFIER'] = 'com.jonghyunkim.nativetoolkit.macuitesthost'
  c.build_settings['INFOPLIST_KEY_NSPrincipalClass'] = 'NSApplication'
end
tests.build_configurations.each do |c|
  c.build_settings.merge!(common)
  c.build_settings['PRODUCT_BUNDLE_IDENTIFIER'] = 'com.jonghyunkim.nativetoolkit.macuitests'
  c.build_settings['TEST_TARGET_NAME'] = 'NtkMacUiTestHost'
end

scheme = Xcodeproj::XCScheme.new
scheme.configure_with_targets(host, tests)
scheme.save_as(path, 'NtkMacUiTests', true)
p.save
puts "wrote #{path}"
