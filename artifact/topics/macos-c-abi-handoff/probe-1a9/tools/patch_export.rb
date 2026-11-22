# patch_export.rb <export dir> <target> <install_at> <hardened 0|1> <sign team|adhoc>
# Sets the 1a-9 settings on the app target in every configuration. The team comes from the TEAM
# environment variable and is never printed.
require 'xcodeproj'
dir, target_name, at, hardened, sign = ARGV
proj_path = dir.end_with?('.xcodeproj') ? dir : (Dir.glob(File.join(dir, '*.xcodeproj')).reject { |x| File.basename(x) == 'GameAssembly.xcodeproj' }.first or abort 'no xcodeproj')
proj = Xcodeproj::Project.open(proj_path)
target = proj.targets.find { |t| t.name == target_name } or abort "no target #{target_name}: #{proj.targets.map(&:name)}"
target.build_configurations.each do |c|
  s = c.build_settings
  defs = Array(s['GCC_PREPROCESSOR_DEFINITIONS'] || ['$(inherited)'])
  defs = defs.flat_map { |d| d.split(' ') }.reject { |d| d.start_with?('NTK_1A9_INSTALL_AT=') }
  defs.unshift('$(inherited)') unless defs.include?('$(inherited)')
  defs << "NTK_1A9_INSTALL_AT=#{at}"
  s['GCC_PREPROCESSOR_DEFINITIONS'] = defs
  s['ENABLE_APP_SANDBOX'] = 'YES'
  s['ENABLE_HARDENED_RUNTIME'] = hardened == '1' ? 'YES' : 'NO'
  if sign == 'adhoc'
    s['CODE_SIGN_STYLE'] = 'Manual'
    s['CODE_SIGN_IDENTITY'] = '-'
    s['DEVELOPMENT_TEAM'] = ''
  else
    s['CODE_SIGN_STYLE'] = 'Automatic'
    s['CODE_SIGN_IDENTITY'] = 'Apple Development'
    s['DEVELOPMENT_TEAM'] = ENV.fetch('TEAM')
  end
end
proj.save
c = target.build_configurations.find { |x| x.name == 'Release' }.build_settings
puts "patched #{File.basename(proj_path)} target=#{target_name} at=#{at} hardened=#{hardened} sign=#{sign == 'adhoc' ? 'adhoc' : 'team'} " \
     "OTHER_LDFLAGS=#{c['OTHER_LDFLAGS'].inspect} DEAD_CODE_STRIPPING=#{c['DEAD_CODE_STRIPPING'].inspect} " \
     "CODE_SIGN_ENTITLEMENTS=#{c['CODE_SIGN_ENTITLEMENTS'].inspect} INFOPLIST_FILE=#{c['INFOPLIST_FILE'].inspect}"
