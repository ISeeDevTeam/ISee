const fs = require('fs');
const path = require('path');
const targetDir = path.join('C:\\Users\\xjcni\\Desktop\\uni stuff\\CMPSC 488\\ISee\\DocFX\\_site');
function walkDir(dir, callback) {
    fs.readdirSync(dir).forEach(f => {
        let dirPath = path.join(dir, f);
        let isDirectory = fs.statSync(dirPath).isDirectory();
        isDirectory ? walkDir(dirPath, callback) : callback(path.join(dir, f));
    });
}
walkDir(targetDir, function(filePath) {
    if (filePath.endsWith('.html')) {
        let content = fs.readFileSync(filePath, 'utf8');
        // Find both corrupted and uncorrupted old versions, just in case
        let regex = /<script>\s*const theme = localStorage.getItem\('theme'\)(?:[^'"]*?)'auto'\s*?\n?\s*(?:const isDarkTheme[^{]*?theme;|document\.documentElement\.setAttribute\('data-bs-theme', theme === 'auto' \? \(window\.matchMedia\('\(prefers-color-scheme: dark\)'\)\.matches \? 'dark' : 'light'\) : theme\))\s*?<\/script>/s;
        let newSnippet = <script>
        const theme = localStorage.getItem('theme') || 'auto'
        const isDarkTheme = globalThis.matchMedia('(prefers-color-scheme: dark)').matches;
        const autoTheme = isDarkTheme ? 'dark' : 'light';
        document.documentElement.dataset.bsTheme = theme === 'auto' ? autoTheme : theme;
      </script>;
        if (regex.test(content)) {
            content = content.replace(regex, newSnippet);
            fs.writeFileSync(filePath, content, 'utf8');
            console.log('Fixed ' + filePath);
        }
    }
});
